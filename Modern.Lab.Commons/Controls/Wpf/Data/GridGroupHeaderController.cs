using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// ModernDataGridControl의 2단 그룹 헤더(상단 그룹 캡션 줄) 담당.
    /// WPF DataGrid는 컬럼을 묶는 상단 헤더를 지원하지 않으므로, 그리드 위에
    /// 얇은 스트립(Canvas)을 얹고 **이웃한 컬럼들이 같은 HeaderGroup 캡션을
    /// 공유하는 구간**마다 그 폭에 맞춘 그룹 셀을 그린다.
    ///
    /// 동기화 규칙:
    /// - 컬럼 실제 폭(ActualWidth) 변화(자동 맞춤·마우스 조절)를 구독해 셀
    ///   위치/폭을 다시 계산한다.
    /// - 가로 스크롤은 스크롤 오프셋만큼 셀을 왼쪽으로 밀고, 고정(Frozen)
    ///   컬럼 구간의 셀은 밀지 않는다 — 고정 구간 위에는 배경 마스크를 깔아
    ///   스크롤 구간 셀이 지나가도 겹쳐 보이지 않게 한다. 그룹이 고정 경계를
    ///   걸치는 구성은 지원하지 않는다 (문서에 명시).
    /// - 그룹은 표시 전용이다 — 정렬/필터/복사/엑셀에는 관여하지 않는다.
    /// </summary>
    internal sealed class GridGroupHeaderController
    {
        private readonly DataGrid grid;
        private readonly Border strip;
        private readonly Canvas canvas;
        private readonly FrameworkElement resourceSource;
        private readonly Func<double> widthRatioGetter;

        // 목록 모양(GridLook.List)인지 — 묶음 머리글도 목록 머리글의 바탕 · 글자 · 선을 따른다(2026-12-06).
        private readonly Func<bool> listLook;

        // 그룹 구간: 시작 컬럼 인덱스/컬럼 수/캡션 + 그려 둔 셀 요소.
        private sealed class GroupRun
        {
            internal int Start;
            internal int Count;
            internal Border Cell;
        }

        private readonly List<GroupRun> runs = new List<GroupRun>();

        // 가림막과 그리는 순서를 지은 때의 고정 칸 수.
        private int builtFrozen = -1;

        // 폭 변화를 구독 중인 컬럼 — 컬럼 재구성 때 해제하고 다시 건다.
        private readonly List<DataGridColumn> watchedColumns = new List<DataGridColumn>();

        // 고정 컬럼 구간을 덮는 배경 마스크 (frozen > 0일 때만 사용).
        private Border frozenMask;

        // 목록 모양의 끝 선 — 마지막 칸 오른쪽에 빈 자리가 남을 때만 보인다(UpdateEndLine).
        private System.Windows.Shapes.Rectangle endLine;

        private ScrollViewer scrollViewer;

        // 재배치 요청 합치기 플래그 — 드래그 리사이즈는 픽셀마다 폭 변경
        // 이벤트가 오므로, 렌더 프레임당 1회만 실제 재배치한다 (그리드 본체
        // 레이아웃과 같은 프레임에 맞춰 어긋나 보이지 않게).
        private bool updateQueued;
        private bool detached;

        internal GridGroupHeaderController(
                DataGrid grid,
                Border strip,
                Canvas canvas,
                FrameworkElement resourceSource,
                Func<double> widthRatioGetter,
                Func<bool> listLook)
        {
            this.grid = grid;
            this.strip = strip;
            this.canvas = canvas;
            this.resourceSource = resourceSource;
            this.widthRatioGetter = widthRatioGetter;
            this.listLook = listLook;

            // 스트립 폭이 바뀌면(리사이즈) 위치만 다시 계산한다.
            this.strip.SizeChanged += delegate { this.RequestUpdatePositions(); };
        }

        /// <summary>
        /// 컬럼 재구성 시 호출 — 그룹 구간을 다시 계산하고 스트립 표시 여부를
        /// 정한다. 그룹이 하나도 없으면 스트립을 숨긴다.
        /// </summary>
        internal void OnColumnsRebuilt(IList<ModernDataGridColumn> definitions)
        {
            this.DetachColumnWatchers();
            this.canvas.Children.Clear();
            this.runs.Clear();
            this.frozenMask = null;
            this.ApplyStripLook();

            bool hasGroups = false;

            if (definitions != null)
            {
                foreach (ModernDataGridColumn definition in definitions)
                {
                    if (definition != null && !string.IsNullOrEmpty(definition.HeaderGroup))
                    {
                        hasGroups = true;
                        break;
                    }
                }
            }

            this.strip.Visibility = hasGroups ? Visibility.Visible : Visibility.Collapsed;

            if (!hasGroups)
            {
                return;
            }

            this.BuildRuns(definitions);
            this.BuildCells();
            this.AttachColumnWatchers();
            this.EnsureScrollHook();
            this.UpdatePositions();

            // 칸 머리글이 놓인 뒤 한 번 더 놓는다 — 지금은 머리글이 아직 없어 끝 선이 계산한 자리에 선다. 폭을 고정한 칸은 폭 변화
            // 알림이 오지 않아 다시 놓을 계기가 따로 없다.
            this.RequestUpdatePositions();
        }

        // 이웃한 같은 캡션을 하나의 구간으로 묶는다 (빈 캡션은 구간 없음).
        private void BuildRuns(IList<ModernDataGridColumn> definitions)
        {
            int index = 0;

            while (index < definitions.Count)
            {
                ModernDataGridColumn definition = definitions[index];
                string caption = definition == null ? string.Empty : definition.HeaderGroup;

                if (string.IsNullOrEmpty(caption))
                {
                    index = index + 1;
                    continue;
                }

                int count = 1;

                while (index + count < definitions.Count
                        && definitions[index + count] != null
                        && caption == definitions[index + count].HeaderGroup)
                {
                    count = count + 1;
                }

                GroupRun run = new GroupRun();
                run.Start = index;
                run.Count = count;
                run.Cell = this.BuildCell(caption, definition.LeftLine);
                this.runs.Add(run);

                index = index + count;
            }
        }

        private bool IsListLook
        {
            get { return this.listLook != null && this.listLook(); }
        }

        private string HeaderBackgroundKey
        {
            get { return this.IsListLook ? "Brush.List.HeaderBackground" : "Brush.GridHeaderBackground"; }
        }

        // 스트립의 바탕과 아래 선 — 목록 모양은 목록 머리글의 바탕 · 머리글 칸 선 색이다.
        private void ApplyStripLook()
        {
            bool list = this.IsListLook;
            this.strip.SetResourceReference(Border.BackgroundProperty, this.HeaderBackgroundKey);
            this.strip.SetResourceReference(Border.BorderBrushProperty, list ? "Brush.List.HeaderColumnLine" : "Brush.Border");
        }

        // 그룹 셀 하나 — 헤더와 같은 배경, 가운데 SemiBold 캡션, 좌우 경계는
        // 컬럼 헤더와 **같은 짧은(14px) 디바이더**를 쓴다. 겹치는 이웃 셀의
        // 디바이더는 같은 자리에 같은 색으로 포개져 하나로 보인다.
        // 목록 모양은 목록 머리글의 글자(크기 · 굵기 · 색)이고, 짧은 디바이더 대신 그 묶음의 첫 칸에 왼쪽 세로선이 켜져 있을 때만
        // 셀 높이의 옅은 선을 왼쪽에 긋는다 — 아래 칸 머리글의 왼쪽 세로선과 이어진다(2026-12-06).
        private Border BuildCell(string caption, bool leftLine)
        {
            bool list = this.IsListLook;
            TextBlock text = new TextBlock();
            text.Text = caption;
            text.FontWeight = list ? (FontWeight)this.resourceSource.FindResource("Font.Weight.Emphasis") : FontWeights.SemiBold;
            text.FontSize = (double)this.resourceSource.FindResource(list ? "Font.Size.List" : "Font.Size.Label");
            text.Foreground = (Brush)this.resourceSource.FindResource(list ? "Brush.List.Text" : "Brush.TextPrimary");
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;

            double widthRatio = this.widthRatioGetter();

            if (Math.Abs(widthRatio - 1d) >= 0.001)
            {
                text.LayoutTransform = GridColumnFactory.CreateWidthTransform(widthRatio);
            }

            Grid content = new Grid();
            content.Children.Add(text);

            if (!list)
            {
                content.Children.Add(BuildEdgeDivider(HorizontalAlignment.Left));
                content.Children.Add(BuildEdgeDivider(HorizontalAlignment.Right));
            }
            else if (leftLine)
            {
                System.Windows.Shapes.Rectangle line = new System.Windows.Shapes.Rectangle();
                line.Width = 1d;
                line.Fill = (Brush)this.resourceSource.FindResource("Brush.List.HeaderColumnLine");
                line.HorizontalAlignment = HorizontalAlignment.Left;
                line.IsHitTestVisible = false;
                content.Children.Add(line);
            }

            Border cell = new Border();
            cell.Background = (Brush)this.resourceSource.FindResource(this.HeaderBackgroundKey);
            cell.Child = content;
            return cell;
        }

        // 그룹 셀 가장자리 디바이더 — 컬럼 헤더 구분선과 같은 문법 (1×14px, Border 톤).
        private System.Windows.Shapes.Rectangle BuildEdgeDivider(HorizontalAlignment edge)
        {
            System.Windows.Shapes.Rectangle divider = new System.Windows.Shapes.Rectangle();
            divider.Width = 1d;
            divider.Height = 14d;
            divider.Fill = (Brush)this.resourceSource.FindResource("Brush.Border");
            divider.HorizontalAlignment = edge;
            divider.VerticalAlignment = VerticalAlignment.Center;
            divider.IsHitTestVisible = false;
            return divider;
        }

        /// <summary>
        /// 고정 칸 수가 바뀌었다(우클릭 Freeze · Unfreeze 포함) — 구간은 그대로 두고 가림막과 그리는 순서를 다시 짓는다.
        /// 전에는 칸을 다시 구성할 때만 지어, 가로로 밀면 스크롤 구간의 묶음 이름이 고정 구간 위로 지나갔다(2026-12-01).
        /// </summary>
        internal void OnFrozenColumnCountChanged()
        {
            if (this.detached || this.runs.Count == 0 || this.builtFrozen == this.grid.FrozenColumnCount)
            {
                return;
            }

            this.canvas.Children.Clear();
            this.frozenMask = null;
            this.BuildCells();
            this.UpdatePositions();
        }

        // 셀/마스크를 캔버스에 올린다 — 스크롤 구간 셀 먼저, 고정 마스크와
        // 고정 구간 셀은 나중에(위에) 올려 스크롤 셀이 밑으로 지나가게 한다.
        private void BuildCells()
        {
            int frozen = this.grid.FrozenColumnCount;
            this.builtFrozen = frozen;

            // 고정 칸이 하나라도 든 묶음은 고정 층(가림막 위)에 올린다 — 고정 경계를 걸친 묶음은 UpdatePositions 가 오른쪽 끝을 그 묶음의
            // 스크롤 쪽 실제 끝(과 보이는 끝)에서 잘라, 경계 오른쪽으로 들어온 다음 묶음 머리글을 가리지 않는다(2026-12-01, 코덱스 8cca7740 ·
            // 7f7006a 검토 — 스크롤 층에 두면 스크롤 쪽 칸이 다 가려졌을 때 고정 칸 위의 이름까지 사라졌다).
            foreach (GroupRun run in this.runs)
            {
                if (!IsFrozenRun(run, frozen))
                {
                    this.canvas.Children.Add(run.Cell);
                }
            }

            if (frozen > 0)
            {
                this.frozenMask = new Border();
                this.frozenMask.Background =
                        (Brush)this.resourceSource.FindResource(this.HeaderBackgroundKey);
                this.canvas.Children.Add(this.frozenMask);

                foreach (GroupRun run in this.runs)
                {
                    if (IsFrozenRun(run, frozen))
                    {
                        this.canvas.Children.Add(run.Cell);
                    }
                }
            }
        }

        private static bool IsFrozenRun(GroupRun run, int frozen)
        {
            return run.Start < frozen;
        }

        // 컬럼 실제 폭 변화 구독 — 자동 맞춤/마우스 폭 조절을 그대로 따라간다.
        private void AttachColumnWatchers()
        {
            foreach (DataGridColumn column in this.grid.Columns)
            {
                DependencyPropertyDescriptor
                        .FromProperty(DataGridColumn.ActualWidthProperty, typeof(DataGridColumn))
                        .AddValueChanged(column, this.OnColumnWidthChanged);
                this.watchedColumns.Add(column);
            }
        }

        internal void Detach()
        {
            this.detached = true;
            this.DetachColumnWatchers();
            this.grid.Loaded -= this.OnGridLoaded;
            if (this.scrollViewer != null)
            {
                this.scrollViewer.ScrollChanged -= this.OnScrollChanged;
                this.scrollViewer = null;
            }
        }
        private void DetachColumnWatchers()
        {
            foreach (DataGridColumn column in this.watchedColumns)
            {
                DependencyPropertyDescriptor
                        .FromProperty(DataGridColumn.ActualWidthProperty, typeof(DataGridColumn))
                        .RemoveValueChanged(column, this.OnColumnWidthChanged);
            }

            this.watchedColumns.Clear();
        }

        private void OnColumnWidthChanged(object sender, EventArgs e)
        {
            this.RequestUpdatePositions();
        }

        /// <summary>
        /// 화면 배율이 바뀌었다 — 끝 선은 마지막 칸 머리글이 장치 픽셀에 맞춰 놓인 자리에 서므로 배치가 끝난 뒤 다시 놓는다. 칸 폭은
        /// 그대로라 폭 변화 알림이 오지 않는다(60.3 폭 다섯 칸의 끝이 100% 에서 301, 200% 에서 301.5 다 — 코덱스 a3bebed6 검토).
        /// </summary>
        internal void OnDpiChanged()
        {
            this.RequestUpdatePositions();
        }

        // 렌더 프레임당 1회로 재배치를 합친다 — 필드 주석 참고.
        private void RequestUpdatePositions()
        {
            if (this.detached || this.updateQueued)
            {
                return;
            }

            this.updateQueued = true;
            this.canvas.Dispatcher.BeginInvoke(
                new Action(delegate
                {
                    this.updateQueued = false;
                    if (!this.detached)
                    {
                        // 밀린 배치를 먼저 끝낸다(2026-12-08) — 끝 선은 마지막 칸 머리글이 실제로 놓인 자리를 읽는다. 칸 폭이 바뀐 직후에는
                        // 이 호출이 머리글의 배치보다 먼저 돌아 계산한 자리(폭의 합)에 선이 서고, 폭이 정수가 아니면 아래 칸 머리글 ·
                        // 본문의 끝 선과 1픽셀 어긋난 채 남았다(코덱스 54767c73 검토). 예약된 호출이라 측정 · 배치 도중이 아니다.
                        this.grid.UpdateLayout();
                        this.UpdatePositions();
                    }
                }),
                System.Windows.Threading.DispatcherPriority.Render);
        }

        // 그리드 템플릿의 스크롤 뷰어를 찾아 가로 스크롤을 구독한다 —
        // 템플릿 적용 전이면 Loaded 이후 다시 시도한다.
        private void EnsureScrollHook()
        {
            if (this.detached || this.scrollViewer != null)
            {
                return;
            }

            this.scrollViewer = this.grid.Template == null
                    ? null
                    : this.grid.Template.FindName("DG_ScrollViewer", this.grid) as ScrollViewer;

            if (this.scrollViewer == null)
            {
                this.grid.Loaded += this.OnGridLoaded;
                return;
            }

            this.scrollViewer.ScrollChanged += this.OnScrollChanged;
        }

        private void OnGridLoaded(object sender, RoutedEventArgs e)
        {
            this.grid.Loaded -= this.OnGridLoaded;
            this.EnsureScrollHook();
            this.UpdatePositions();
        }

        // 가로로 밀리거나 칸이 보이는 폭이 바뀌면(세로 스크롤바가 생기거나 사라짐) 다시 배치한다 — 고정 경계를 걸친 묶음의 이름은
        // 보이는 폭을 기준으로 놓인다(2026-12-01, 코덱스 6a16e059 검토).
        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (Math.Abs(e.HorizontalChange) > 0.001 || Math.Abs(e.ViewportWidthChange) > 0.001)
            {
                // 예약하지 않고 그 자리에서 다시 놓는다(2026-12-08) — 스크롤 알림은 칸 머리글이 움직인 배치가 끝난 직후, 그 화면을 그리기 전에
                // 온다. 예약했다가 놓으면 칸 머리글은 이미 움직였는데 묶음 이름은 다음 프레임에야 따라와 그 사이 머리글이 어긋나 보였다.
                if (!this.detached)
                {
                    this.UpdatePositions();
                }
            }
        }

        // 칸이 보이는 오른쪽 끝(스트립 좌표) — 스크롤 영역의 보이는 폭, 없으면 칸 폭 합.
        private double VisibleRight(double columnsWidth)
        {
            return this.scrollViewer != null && this.scrollViewer.ViewportWidth > 0d ? this.scrollViewer.ViewportWidth : columnsWidth;
        }

        // 셀 위치/폭 재계산 — 스크롤 구간 셀은 가로 오프셋만큼 왼쪽으로 민다.
        private void UpdatePositions()
        {
            if (this.runs.Count == 0 || this.strip.Visibility != Visibility.Visible)
            {
                return;
            }

            int frozen = this.grid.FrozenColumnCount;
            double offset = this.scrollViewer == null ? 0d : this.scrollViewer.HorizontalOffset;
            double stripHeight = this.canvas.ActualHeight;

            // 컬럼 왼쪽 누적 오프셋 미리 계산.
            int columnCount = this.grid.Columns.Count;
            double[] lefts = new double[columnCount + 1];

            for (int index = 0; index < columnCount; index++)
            {
                lefts[index + 1] = lefts[index] + this.grid.Columns[index].ActualWidth;
            }

            foreach (GroupRun run in this.runs)
            {
                if (run.Start >= columnCount)
                {
                    run.Cell.Visibility = Visibility.Collapsed;
                    continue;
                }

                int endIndex = Math.Min(run.Start + run.Count, columnCount);
                double left = lefts[run.Start];
                double width = lefts[endIndex] - left;

                if (run.Start >= frozen)
                {
                    left = left - offset;
                }
                else if (endIndex > frozen)
                {
                    // 고정 경계를 걸친 묶음 — 고정 층에서 묶음의 첫 칸(고정 칸)부터 스크롤 쪽에서 실제로 보이는 끝(그 묶음의 밀린 끝과
                    // 칸이 보이는 오른쪽 끝 중 앞선 것, 가림막 끝보다 앞이면 가림막 끝)까지를 한 칸으로 그린다. 이름은 묶음이 보이는 구간의
                    // 가운데에 놓이고, 스크롤 쪽 칸이 다 가려져도 고정 칸 위에 남으며, 오른쪽 끝이 그 묶음의 끝에서 잘려 다음 묶음을 가리지
                    // 않는다. 창이 고정 칸 합계보다 좁으면 오른쪽 끝은 보이는 폭에서 멈춰 이름이 화면 안에 남는다. 가로 스크롤 · 보이는 폭이
                    // 바뀌면 다시 놓인다(2026-12-01 · 2026-12-02, 코덱스 7b631ace · 3233ef5c · 7f7006a · e625521 검토).
                    double viewRight = this.VisibleRight(lefts[columnCount]);
                    double visibleRight = Math.Min(lefts[endIndex] - offset, viewRight);
                    width = Math.Min(Math.Max(lefts[frozen], visibleRight), viewRight) - left;
                }

                run.Cell.Visibility = Visibility.Visible;
                run.Cell.Width = Math.Max(0d, width);
                run.Cell.Height = stripHeight;
                Canvas.SetLeft(run.Cell, left);
                Canvas.SetTop(run.Cell, 0d);
            }

            if (this.frozenMask != null)
            {
                int maskEnd = Math.Min(frozen, columnCount);
                this.frozenMask.Width = Math.Max(0d, lefts[maskEnd]);
                this.frozenMask.Height = stripHeight;
                Canvas.SetLeft(this.frozenMask, 0d);
                Canvas.SetTop(this.frozenMask, 0d);
            }

            this.UpdateEndLine(stripHeight);
        }

        // 목록 모양의 끝 선(2026-12-08) — 마지막 칸 오른쪽에 빈 자리가 남으면 그 칸의 오른쪽 끝(빈 자리의 첫 픽셀)에 띠 높이의 선을
        // 긋는다. 긋는 조건과 자리는 아래 칸 머리글 · 본문의 끝 선과 한 곳(GridCellMergeController.TryEndLineEdge)에서 받아 그 선과
        // 같은 픽셀로 이어진다. 선이 없으면 띠의 바탕이 빈 자리로 이어져 마지막 묶음이 그만큼 넓어 보였다.
        private void UpdateEndLine(double stripHeight)
        {
            double edge;

            if (!GridCellMergeController.TryEndLineEdge(this.grid, this.scrollViewer, this.IsListLook, this.canvas, out edge))
            {
                if (this.endLine != null)
                {
                    this.endLine.Visibility = Visibility.Collapsed;
                }

                return;
            }

            if (this.endLine == null)
            {
                this.endLine = new System.Windows.Shapes.Rectangle();
                this.endLine.Width = 1d;
                this.endLine.Fill = (Brush)this.resourceSource.FindResource("Brush.List.HeaderColumnLine");
                this.endLine.SnapsToDevicePixels = true;
                this.endLine.IsHitTestVisible = false;
            }

            // 셀을 다시 지으면 캔버스가 비워진다 — 그때마다 맨 위에 다시 올린다.
            if (this.endLine.Parent == null)
            {
                this.canvas.Children.Add(this.endLine);
            }

            this.endLine.Height = stripHeight;
            this.endLine.Visibility = Visibility.Visible;
            Canvas.SetLeft(this.endLine, edge);
            Canvas.SetTop(this.endLine, 0d);
        }
    }
}
