using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Modern.Lab.Controls.Wpf.Common;

namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// 세로 레일 목록 — 한 Lot 의 Wafer · Chip · Lamella 를 한 줄에 하나씩, 레일 위 노드로 보인다(2026-11-26).
    ///
    /// 한 줄의 구성(왼쪽부터): 노드(번호) · 노드 옆 칸(SideTop/SideBottom, 예: Finger A / Left) · 첫째 줄 큰 글자(Title, 전체 Id)와
    /// 둘째 줄(Code 칸 + Text) · 오른쪽 두 줄 높이 칸(Tag) · 상태 글자(TargetText/RunningText). 값이 빈 자리는 그리지 않고,
    /// 목록 전체에서 한 줄이라도 값이 있으면 그 칸 폭을 모든 줄에 두어 세로 정렬을 지킨다. 오른쪽 칸은 목록에서 가장 긴 본문
    /// 바로 뒤에 붙고, 창이 더 넓으면 남는 폭은 줄 끝에 남는다.
    ///
    /// 상태(<see cref="WaferRailState"/>)는 화면이 정한다 — Target 은 노드를 채우고 줄 바탕을 칠하며, Running 은 노드 테두리를 따라
    /// 빛이 돈다(점선 오프셋 애니메이션이라 원 · 사각 · 막대 어느 모양에서도 둘레를 따라 돈다). Excluded 는 줄을 옅게 한다.
    /// 회전은 컨트롤이 보일 때만 돌고, 숨거나 내려가면 멈춘다(<c>ModernBusyOverlay</c> 와 같은 이유 — 보이지 않는 애니메이션이
    /// 렌더 스레드를 계속 깨우지 않게).
    ///
    /// 데이터 무관 — 서버 컬럼을 모른다. 화면이 조회 결과에서 <see cref="WaferRailEntry"/> 를 채워 <see cref="SetEntries"/> 로 넘긴다.
    ///
    /// 글자는 공통 장평(<see cref="FontWidthScaling"/>)을 따른다 — 첫째 줄 Id 의 90% 는 그 위에 한 번 더 곱하고, 장평이 바뀌면
    /// 칸 폭을 다시 잰다. 상태 글자 칸은 상한이 있어 긴 문구가 본문(Id · Recipe)을 밀어내지 않는다. 목록은 키보드로도
    /// 스크롤된다(Tab 으로 들어와 방향키 · Page Up/Down).
    ///
    /// 체크 모드(<see cref="CheckOnClick"/>, 2026-11-28 — Job 확인 창이 처음 쓴다): 줄을 누르거나 방향키로 옮긴 줄에서 Space 를
    /// 누르면 그 줄의 <see cref="WaferRailEntry.Checked"/> 가 바뀌고 <see cref="CheckedChanged"/> 가 한 번 난다. 이때는 State 대신
    /// Checked 로 그린다 — 체크 = Target 모양(TargetText), 미체크 = Excluded 모양, 회전 없음. 상태 글자 칸은 처음부터 잡아 체크가
    /// 바뀌어도 칸 폭이 움직이지 않고, 다시 그려도 스크롤 위치 · 포커스 줄이 그대로다. 끄면(기본) 지금처럼 보기 전용이다.
    /// </summary>
    public partial class ModernWaferRailControl : UserControl
    {
        /// <summary>노드 모양 — Wafer 원 · Chip 둥근 사각 · Lamella 막대.</summary>
        public static readonly DependencyProperty NodeShapeProperty =
            DependencyProperty.Register(
                "NodeShape",
                typeof(WaferRailShape),
                typeof(ModernWaferRailControl),
                new PropertyMetadata(WaferRailShape.Circle, OnLayoutPropertyChanged));

        /// <summary>목록이 비었을 때 가운데 보이는 문구.</summary>
        public static readonly DependencyProperty EmptyTextProperty =
            DependencyProperty.Register(
                "EmptyText",
                typeof(string),
                typeof(ModernWaferRailControl),
                new PropertyMetadata("Nothing is listed.", OnLayoutPropertyChanged));

        /// <summary>Target 줄 오른쪽 글자.</summary>
        public static readonly DependencyProperty TargetTextProperty =
            DependencyProperty.Register(
                "TargetText",
                typeof(string),
                typeof(ModernWaferRailControl),
                new PropertyMetadata("In job", OnLayoutPropertyChanged));

        /// <summary>Running 줄 오른쪽 글자.</summary>
        public static readonly DependencyProperty RunningTextProperty =
            DependencyProperty.Register(
                "RunningText",
                typeof(string),
                typeof(ModernWaferRailControl),
                new PropertyMetadata("Running", OnLayoutPropertyChanged));

        /// <summary>체크 모드 — 켜면 줄 클릭 · Space 로 체크를 바꾸고 State 대신 Checked 로 그린다.</summary>
        public static readonly DependencyProperty CheckOnClickProperty =
            DependencyProperty.Register(
                "CheckOnClick",
                typeof(bool),
                typeof(ModernWaferRailControl),
                new PropertyMetadata(false, OnLayoutPropertyChanged));

        // 공통 장평을 듣는 내부 속성 — 상속되는 가로 변환을 자기 자신에 바인딩해, 장평이 바뀌면 다시 그려 상태 글자 칸 폭을 다시 잰다.
        private static readonly DependencyProperty WidthRatioWatchProperty =
            DependencyProperty.Register(
                "WidthRatioWatch",
                typeof(Transform),
                typeof(ModernWaferRailControl),
                new PropertyMetadata(null, OnLayoutPropertyChanged));

        // 줄 · 칸 크기 — 이 컨트롤만의 배치 값이라 토큰으로 올리지 않는다(ModernSlotMapMini 의 셀 크기와 같은 취급).
        private const double nodeSize = 26d;
        private const double nodeColumnWidth = 40d;
        private const double nodeBorderThickness = 1.5d;
        private const double squareRadius = 6d;
        private const double barRadius = 5d;
        private const double barWidthRatio = 0.62d;
        private const double rowHeightTwoLines = 54d;
        private const double rowHeightOneLine = 40d;
        private const double railThickness = 1.5d;
        private const double sideWidth = 46d;
        private const double boxHeight = 38d;
        private const double tagWidth = 44d;
        private const double codeWidth = 34d;
        private const double codeHeight = 18d;
        private const double stateMaxWidth = 96d;
        private const double fillerWeight = 0.0001d;
        private const double titleWidthRatio = 0.9d;
        private const double excludedOpacity = 0.5d;
        private const double ringGap = 4d;
        private const double ringThickness = 2d;
        private const double ringArcRatio = 0.28d;
        private const double ringSeconds = 1.1d;
        private const double toolTipMaxWidth = 360d;

        private readonly List<WaferRailEntry> entries = new List<WaferRailEntry>();
        private readonly List<Shape> rings = new List<Shape>();
        private readonly List<Grid> rowGrids = new List<Grid>();
        private readonly List<FrameworkElement> bodies = new List<FrameworkElement>();
        private readonly List<Border> focusFrames = new List<Border>();
        private bool ringsRunning;
        private int focusIndex = -1;

        /// <summary>빈 목록으로 만든다.</summary>
        public ModernWaferRailControl()
        {
            this.InitializeComponent();
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
            this.IsVisibleChanged += this.OnIsVisibleChanged;
            this.RailScroll.PreviewKeyDown += this.OnRailPreviewKeyDown;
            this.RailScroll.IsKeyboardFocusWithinChanged += this.OnRailFocusWithinChanged;
            this.EmptyBlock.Margin = new Thickness(this.Number("Space.Lg"));
            ApplyWidthRatio(this.EmptyBlock);

            Binding watch = new Binding();
            watch.Path = new PropertyPath(FontWidthScaling.TextWidthTransformProperty);
            watch.RelativeSource = RelativeSource.Self;
            this.SetBinding(WidthRatioWatchProperty, watch);
            this.Rebuild();
        }

        /// <summary>체크 모드에서 줄의 체크가 바뀔 때 난다 — 줄 클릭 · Space 는 한 번, CheckAll · UncheckAll 은 바뀐 줄이 있을 때 한 번.
        /// SetEntries 로는 나지 않는다.</summary>
        public event EventHandler CheckedChanged;

        /// <summary>노드 모양.</summary>
        public WaferRailShape NodeShape
        {
            get { return (WaferRailShape)this.GetValue(NodeShapeProperty); }
            set { this.SetValue(NodeShapeProperty, value); }
        }

        /// <summary>목록이 비었을 때 문구.</summary>
        public string EmptyText
        {
            get { return (string)this.GetValue(EmptyTextProperty); }
            set { this.SetValue(EmptyTextProperty, value); }
        }

        /// <summary>Target 줄 오른쪽 글자.</summary>
        public string TargetText
        {
            get { return (string)this.GetValue(TargetTextProperty); }
            set { this.SetValue(TargetTextProperty, value); }
        }

        /// <summary>Running 줄 오른쪽 글자.</summary>
        public string RunningText
        {
            get { return (string)this.GetValue(RunningTextProperty); }
            set { this.SetValue(RunningTextProperty, value); }
        }

        /// <summary>체크 모드 — 켜면 줄 클릭 · Space 로 체크를 바꾸고 State 대신 Checked 로 그린다.</summary>
        public bool CheckOnClick
        {
            get { return (bool)this.GetValue(CheckOnClickProperty); }
            set { this.SetValue(CheckOnClickProperty, value); }
        }

        /// <summary>지금 보이는 줄 수.</summary>
        public int EntryCount
        {
            get { return this.entries.Count; }
        }

        /// <summary>지금 보이는 줄 가운데 Checked 인 줄 수.</summary>
        public int CheckedCount
        {
            get
            {
                int count = 0;

                foreach (WaferRailEntry entry in this.entries)
                {
                    if (entry.Checked)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>회전 중인(Running) 노드 수 — 컨트롤이 보이지 않으면 0 이다.</summary>
        public int SpinningCount
        {
            get { return this.ringsRunning ? this.rings.Count : 0; }
        }

        /// <summary>줄 목록을 통째로 바꾼다(재조회 = 재할당). null 이면 비운다 — null 항목은 건너뛴다.</summary>
        public void SetEntries(IEnumerable<WaferRailEntry> items)
        {
            this.entries.Clear();

            if (items != null)
            {
                foreach (WaferRailEntry item in items)
                {
                    if (item != null)
                    {
                        this.entries.Add(item);
                    }
                }
            }

            this.focusIndex = this.CheckOnClick && this.RailScroll.IsKeyboardFocusWithin && this.entries.Count > 0 ? 0 : -1;
            this.Rebuild();
        }

        /// <summary>모든 줄을 체크한다. 바뀐 줄이 있으면 CheckedChanged 가 한 번 난다.</summary>
        public void CheckAll()
        {
            this.SetAllChecked(true);
        }

        /// <summary>모든 줄의 체크를 푼다. 바뀐 줄이 있으면 CheckedChanged 가 한 번 난다.</summary>
        public void UncheckAll()
        {
            this.SetAllChecked(false);
        }

        private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernWaferRailControl control = d as ModernWaferRailControl;

            if (control != null && control.RowHost != null)
            {
                control.Rebuild();
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            this.UpdateRings();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            this.StopRings();
        }

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            this.UpdateRings();
        }

        private void Rebuild()
        {
            this.StopRings();
            this.rings.Clear();
            this.rowGrids.Clear();
            this.bodies.Clear();
            this.focusFrames.Clear();
            this.RowHost.Children.Clear();
            this.EmptyBlock.Text = this.EmptyText ?? string.Empty;
            this.EmptyBlock.Visibility = this.entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (this.entries.Count == 0)
            {
                return;
            }

            RailColumns columns = RailColumns.Of(this.entries, this.CheckOnClick);
            double rowHeight = columns.Side || columns.SecondLine ? rowHeightTwoLines : rowHeightOneLine;
            double stateColumnWidth = columns.State ? this.StateColumnWidth() : 0d;

            for (int index = 0; index < this.entries.Count; index++)
            {
                this.RowHost.Children.Add(this.BuildRow(this.entries[index], index, rowHeight, columns, stateColumnWidth));
            }

            this.FitBodyWidth();
            this.UpdateRings();
        }

        // 오른쪽 칸(Tag · 상태 글자)을 가장 긴 본문 바로 뒤에 붙인다 — 줄마다 본문(Id · 둘째 줄)을 폭 제한 없이 재어 가장 넓은 폭을
        // 모든 줄 본문 칸의 최대 폭으로 준다. 본문 칸은 남는 폭을 거의 다 받다가 그 폭에서 멈추고, 그 뒤 남는 폭은 줄 끝의 빈 칸이
        // 받는다(줄 바탕은 끝까지). 창이 좁으면 지금처럼 본문 칸이 줄어 말줄임된다.
        private void FitBodyWidth()
        {
            double widest = 0d;

            foreach (FrameworkElement body in this.bodies)
            {
                body.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                widest = Math.Max(widest, body.DesiredSize.Width);
            }

            double bodyMaxWidth = Math.Ceiling(widest) + 1d;

            foreach (Grid grid in this.rowGrids)
            {
                grid.ColumnDefinitions[2].MaxWidth = bodyMaxWidth;
            }
        }

        private FrameworkElement BuildRow(
                WaferRailEntry entry, int index, double rowHeight, RailColumns columns, double stateColumnWidth)
        {
            bool first = index == 0;
            bool last = index == this.entries.Count - 1;
            bool lit = this.IsLitEntry(entry);
            bool running = !this.CheckOnClick && entry.State == WaferRailState.Running;
            bool dimmed = this.CheckOnClick ? !entry.Checked : entry.State == WaferRailState.Excluded;
            Border row = new Border();
            row.Height = rowHeight;
            row.CornerRadius = this.Radius("Radius.Md");
            row.Padding = new Thickness(0, 0, this.Number("Space.Md"), 0);
            row.Background = Brushes.Transparent;

            if (lit)
            {
                row.SetResourceReference(Border.BackgroundProperty, "Brush.InfoBackground");
            }

            if (this.CheckOnClick)
            {
                row.Tag = index;
                row.Cursor = Cursors.Hand;
                row.MouseLeftButtonDown += this.OnRowMouseLeftButtonDown;
                row.MouseEnter += this.OnRowMouseEnter;
                row.MouseLeave += this.OnRowMouseLeave;
            }

            if (!string.IsNullOrEmpty(entry.ToolTip))
            {
                // 긴 값(공백 없는 Id 포함)이 화면 폭을 넘어 잘리지 않게 정해진 폭에서 줄바꿈한다.
                TextBlock tip = new TextBlock();
                tip.Text = entry.ToolTip;
                tip.MaxWidth = toolTipMaxWidth;
                tip.TextWrapping = TextWrapping.Wrap;
                row.ToolTip = tip;
            }

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(nodeColumnWidth) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = columns.Side ? GridLength.Auto : new GridLength(0) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = columns.Tag ? GridLength.Auto : new GridLength(0) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(stateColumnWidth) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(fillerWeight, GridUnitType.Star) });
            this.rowGrids.Add(grid);

            if (!(first && last))
            {
                Rectangle rail = new Rectangle();
                rail.Width = railThickness;
                rail.HorizontalAlignment = HorizontalAlignment.Center;
                rail.VerticalAlignment = VerticalAlignment.Stretch;
                rail.Margin = new Thickness(0, first ? rowHeight / 2d : 0d, 0, last ? rowHeight / 2d : 0d);
                rail.SetResourceReference(Shape.FillProperty, lit ? "Brush.InfoBorder" : "Brush.Border");
                grid.Children.Add(rail);
            }

            FrameworkElement node = this.BuildNode(entry, lit, running);
            Border nodeShape = node as Border;
            Border plate = null;

            // 옅게 그리는 노드 뒤에 같은 모양의 불투명 바탕을 깐다 — 없으면 반투명 노드 안으로 레일 선이 비친다.
            if (dimmed && nodeShape != null)
            {
                plate = new Border();
                plate.Width = nodeShape.Width;
                plate.Height = nodeShape.Height;
                plate.CornerRadius = nodeShape.CornerRadius;
                plate.HorizontalAlignment = HorizontalAlignment.Center;
                plate.VerticalAlignment = VerticalAlignment.Center;
                plate.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
                Grid.SetColumn(plate, 0);
                grid.Children.Add(plate);
            }

            Grid.SetColumn(node, 0);
            grid.Children.Add(node);

            if (columns.Side)
            {
                FrameworkElement side = this.BuildSide(entry, lit);
                Grid.SetColumn(side, 1);
                grid.Children.Add(side);
            }

            FrameworkElement content = this.BuildContent(entry, columns);
            Grid.SetColumn(content, 2);
            grid.Children.Add(content);
            this.bodies.Add(content);

            if (columns.Tag)
            {
                FrameworkElement tag = this.BuildTag(entry);
                Grid.SetColumn(tag, 3);
                grid.Children.Add(tag);
            }

            if (columns.State && lit)
            {
                string stateText = running ? this.RunningText : this.TargetText;
                TextBlock state = new TextBlock();
                state.Text = stateText;
                state.FontSize = this.Number("Font.Size.Label");
                state.HorizontalAlignment = HorizontalAlignment.Right;
                state.VerticalAlignment = VerticalAlignment.Center;
                state.TextTrimming = TextTrimming.CharacterEllipsis;
                state.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");

                if (this.StateTextWidth(stateText) + this.Number("Space.Sm") > stateColumnWidth)
                {
                    state.ToolTip = stateText;
                }

                ApplyWidthRatio(state);
                Grid.SetColumn(state, 4);
                grid.Children.Add(state);
            }

            // 대상이 아닌 줄은 내용만 옅게 한다 — 레일 선은 그대로 두어 줄 사이로 끊기지 않게 이어진다.
            if (dimmed)
            {
                foreach (UIElement child in grid.Children)
                {
                    if (!(child is Rectangle) && child != plate)
                    {
                        child.Opacity = excludedOpacity;
                    }
                }
            }

            // 체크 모드의 포커스 줄 테두리 — 줄 테두리 두께를 쓰면 레일 선이 줄 사이에서 끊기므로, 배치에 끼지 않는 겹친 테두리로
            // 그린다(오른쪽 여백까지 덮는다). 옅게 하기 뒤에 넣어 미체크 줄에서도 진하게 보인다.
            if (this.CheckOnClick)
            {
                Border frame = new Border();
                frame.BorderThickness = new Thickness(this.Number("Size.FocusThickness"));
                frame.CornerRadius = this.Radius("Radius.Md");
                frame.Margin = new Thickness(0, 0, -this.Number("Space.Md"), 0);
                frame.IsHitTestVisible = false;
                Grid.SetColumnSpan(frame, grid.ColumnDefinitions.Count);
                grid.Children.Add(frame);
                this.focusFrames.Add(frame);
                this.ApplyFocusFrame(frame, index);
            }

            row.Child = grid;
            return row;
        }

        // 노드 — 모양 · 채움 · 번호. Running 이면 노드보다 조금 큰 둘레 위로 짧은 호가 돈다.
        private FrameworkElement BuildNode(WaferRailEntry entry, bool lit, bool running)
        {
            double width = nodeSize;
            double height = nodeSize;
            double radius = nodeSize / 2d;

            if (this.NodeShape == WaferRailShape.Square)
            {
                width = nodeSize - 2d;
                height = nodeSize - 2d;
                radius = squareRadius;
            }
            else if (this.NodeShape == WaferRailShape.Bar)
            {
                width = Math.Round(nodeSize * barWidthRatio);
                radius = barRadius;
            }

            Border node = new Border();
            node.Width = width;
            node.Height = height;
            node.CornerRadius = new CornerRadius(radius);
            node.BorderThickness = new Thickness(nodeBorderThickness);
            node.HorizontalAlignment = HorizontalAlignment.Center;
            node.VerticalAlignment = VerticalAlignment.Center;
            node.SetResourceReference(Border.BackgroundProperty, lit ? "Brush.Accent" : "Brush.Surface");
            node.SetResourceReference(Border.BorderBrushProperty, lit ? "Brush.Accent" : "Brush.BorderHover");

            TextBlock number = new TextBlock();
            number.Text = entry.Number ?? string.Empty;
            number.FontSize = this.Number("Font.Size.SubLabel");
            number.FontWeight = FontWeights.SemiBold;
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Center;
            number.SetResourceReference(TextBlock.ForegroundProperty, lit ? "Brush.OnAccent" : "Brush.TextSecondary");
            ApplyWidthRatio(number);
            node.Child = number;

            if (!running)
            {
                return node;
            }

            double ringWidth = width + (ringGap + ringThickness) * 2d;
            double ringHeight = height + (ringGap + ringThickness) * 2d;
            double ringRadius = Math.Min(radius + ringGap, Math.Min(ringWidth, ringHeight) / 2d);

            Rectangle ring = new Rectangle();
            ring.Width = ringWidth;
            ring.Height = ringHeight;
            ring.RadiusX = ringRadius;
            ring.RadiusY = ringRadius;
            ring.StrokeThickness = ringThickness;
            ring.Fill = Brushes.Transparent;
            ring.SetResourceReference(Shape.StrokeProperty, "Brush.Accent");

            // 둘레(px)를 선 두께 단위로 바꿔 짧은 호 하나 + 나머지 빈칸의 점선을 만든다. 오프셋을 둘레 한 바퀴만큼 움직이면
            // 호가 모양을 따라 한 바퀴 돈다.
            double perimeter = 2d * (ringWidth + ringHeight) - (8d - 2d * Math.PI) * ringRadius;
            double loop = perimeter / ringThickness;
            ring.StrokeDashArray = new DoubleCollection(new double[] { loop * ringArcRatio, loop * (1d - ringArcRatio) });
            ring.StrokeDashCap = PenLineCap.Round;
            ring.Tag = loop;
            this.rings.Add(ring);

            Grid holder = new Grid();
            holder.Width = ringWidth;
            holder.Height = ringHeight;
            holder.HorizontalAlignment = HorizontalAlignment.Center;
            holder.VerticalAlignment = VerticalAlignment.Center;
            holder.Children.Add(ring);
            holder.Children.Add(node);
            return holder;
        }

        // 노드 옆 칸 — 위 글자(굵게) · 아래 글자(작게). 같은 폭이라 줄마다 세로로 가지런하다.
        private FrameworkElement BuildSide(WaferRailEntry entry, bool lit)
        {
            Border box = new Border();
            box.Width = sideWidth;
            box.Height = boxHeight;
            box.Margin = new Thickness(0, 0, this.Number("Space.Md"), 0);
            box.BorderThickness = new Thickness(1);
            box.CornerRadius = this.Radius("Radius.Md");
            box.VerticalAlignment = VerticalAlignment.Center;
            box.SetResourceReference(Border.BorderBrushProperty, lit ? "Brush.InfoBorder" : "Brush.BorderSubtle");

            bool empty = string.IsNullOrEmpty(entry.SideTop) && string.IsNullOrEmpty(entry.SideBottom);

            if (empty)
            {
                box.BorderThickness = new Thickness(0);
                return box;
            }

            StackPanel stack = new StackPanel();
            stack.VerticalAlignment = VerticalAlignment.Center;
            stack.HorizontalAlignment = HorizontalAlignment.Center;

            TextBlock top = new TextBlock();
            top.Text = entry.SideTop ?? string.Empty;
            top.FontSize = this.Number("Font.Size.BodyLg");
            top.FontWeight = FontWeights.SemiBold;
            top.HorizontalAlignment = HorizontalAlignment.Center;
            top.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextPrimary");
            ApplyWidthRatio(top);
            stack.Children.Add(top);

            TextBlock bottom = new TextBlock();
            bottom.Text = entry.SideBottom ?? string.Empty;
            bottom.FontSize = this.Number("Font.Size.SubLabel");
            bottom.HorizontalAlignment = HorizontalAlignment.Center;
            bottom.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextSecondary");
            ApplyWidthRatio(bottom);
            stack.Children.Add(bottom);

            box.Child = stack;
            return box;
        }

        // 첫째 줄 전체 Id(좁은 굵은 글씨) · 둘째 줄 Code 칸 + Text. 둘째 줄은 Code 칸(목록에 한 줄이라도 Code 가 있으면 폭을 둔다)과
        // 남은 폭을 다 쓰는 Text 칸으로 나눠, 긴 Text 는 그 폭 안에서 끝이 말줄임된다.
        private FrameworkElement BuildContent(WaferRailEntry entry, RailColumns columns)
        {
            StackPanel stack = new StackPanel();
            stack.VerticalAlignment = VerticalAlignment.Center;
            stack.Margin = new Thickness(2d, 0, this.Number("Space.Sm"), 0);

            // Id 의 90% 축소는 글자 자신에, 공통 장평은 감싼 테두리에 건다 — 두 변환이 곱해진다.
            TextBlock title = new TextBlock();
            title.Text = entry.Title ?? string.Empty;
            title.FontSize = this.Number("Font.Size.Title");
            title.FontWeight = FontWeights.SemiBold;
            title.TextTrimming = TextTrimming.CharacterEllipsis;
            title.LayoutTransform = new ScaleTransform(titleWidthRatio, 1d);
            title.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextPrimary");

            Border titleHost = new Border();
            titleHost.Child = title;
            ApplyWidthRatio(titleHost);
            stack.Children.Add(titleHost);

            if (!columns.SecondLine)
            {
                return stack;
            }

            double codeGap = this.Number("Space.Sm");
            Grid line = new Grid();
            line.Margin = new Thickness(0, 3d, 0, 0);
            line.MinHeight = codeHeight;
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(columns.Code ? codeWidth + codeGap : 0d) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            if (!string.IsNullOrEmpty(entry.Code))
            {
                Border code = new Border();
                code.Width = codeWidth;
                code.Height = codeHeight;
                code.HorizontalAlignment = HorizontalAlignment.Left;
                code.CornerRadius = this.Radius("Radius.Sm");
                code.SetResourceReference(Border.BackgroundProperty, "Brush.NeutralBackground");

                TextBlock codeText = new TextBlock();
                codeText.Text = entry.Code;
                codeText.FontSize = this.Number("Font.Size.Label");
                codeText.FontWeight = FontWeights.SemiBold;
                codeText.HorizontalAlignment = HorizontalAlignment.Center;
                codeText.VerticalAlignment = VerticalAlignment.Center;
                codeText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextPrimary");
                ApplyWidthRatio(codeText);
                code.Child = codeText;
                Grid.SetColumn(code, 0);
                line.Children.Add(code);
            }

            if (!string.IsNullOrEmpty(entry.Text))
            {
                TextBlock text = new TextBlock();
                text.Text = entry.Text;
                text.FontSize = this.Number("Font.Size.Label");
                text.VerticalAlignment = VerticalAlignment.Center;
                text.TextTrimming = TextTrimming.CharacterEllipsis;
                text.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Family.Mono");
                text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextSecondary");
                ApplyWidthRatio(text);
                Grid.SetColumn(text, 1);
                line.Children.Add(text);
            }

            stack.Children.Add(line);
            return stack;
        }

        // 오른쪽 두 줄 높이 칸 — 값 가운데.
        private FrameworkElement BuildTag(WaferRailEntry entry)
        {
            Border box = new Border();
            box.Width = tagWidth;
            box.Height = boxHeight;
            box.Margin = new Thickness(this.Number("Space.Sm"), 0, this.Number("Space.Sm"), 0);
            box.CornerRadius = this.Radius("Radius.Md");
            box.VerticalAlignment = VerticalAlignment.Center;

            if (string.IsNullOrEmpty(entry.Tag))
            {
                return box;
            }

            box.BorderThickness = new Thickness(1);
            box.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");

            TextBlock text = new TextBlock();
            text.Text = entry.Tag;
            text.FontSize = this.Number("Font.Size.Body");
            text.FontWeight = FontWeights.SemiBold;
            text.HorizontalAlignment = HorizontalAlignment.Center;
            text.VerticalAlignment = VerticalAlignment.Center;
            text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextSecondary");
            ApplyWidthRatio(text);
            box.Child = text;
            return box;
        }

        // 상태 글자 칸 폭 — 두 문구(TargetText · RunningText)를 지금 글꼴 · 장평으로 재어 넓은 쪽에 맞추되 stateMaxWidth 를 넘지 않는다.
        // 상한을 넘는 문구는 칸 안에서 끝이 말줄임되고 풍선 글자로 전체가 보인다 — 문구 하나가 본문(Id · Recipe) 폭을 빼앗지 않게.
        // 문구나 장평이 바뀌면 다시 잰다. 체크 모드는 돌지 않으므로 TargetText 만 잰다.
        private double StateColumnWidth()
        {
            double widest = this.CheckOnClick
                    ? this.StateTextWidth(this.TargetText)
                    : Math.Max(this.StateTextWidth(this.TargetText), this.StateTextWidth(this.RunningText));
            return Math.Min(widest + this.Number("Space.Sm"), stateMaxWidth);
        }

        // 상태 문구 하나가 그려질 폭(장평 반영).
        private double StateTextWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0d;
            }

            Typeface typeface = new Typeface(this.FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText formatted = new FormattedText(
                    text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, this.Number("Font.Size.Label"),
                    Brushes.Black, pixelsPerDip);
            ScaleTransform scale = FontWidthScaling.GetTextWidthTransform(this) as ScaleTransform;
            double ratio = scale == null ? 1d : scale.ScaleX;
            return Math.Ceiling(formatted.WidthIncludingTrailingWhitespace * ratio);
        }

        // 공통 장평 — 루트가 물려주는 가로 변환을 글자 요소가 그대로 받는다(다른 모던 컨트롤과 같은 규약).
        private static void ApplyWidthRatio(FrameworkElement element)
        {
            Binding binding = new Binding();
            binding.Path = new PropertyPath(FontWidthScaling.TextWidthTransformProperty);
            binding.RelativeSource = RelativeSource.Self;
            element.SetBinding(FrameworkElement.LayoutTransformProperty, binding);
        }

        private void UpdateRings()
        {
            if (this.IsLoaded && this.IsVisible)
            {
                this.StartRings();
            }
            else
            {
                this.StopRings();
            }
        }

        private void StartRings()
        {
            if (this.ringsRunning || this.rings.Count == 0)
            {
                return;
            }

            foreach (Shape ring in this.rings)
            {
                double loop = ring.Tag is double ? (double)ring.Tag : 0d;
                DoubleAnimation spin = new DoubleAnimation(0d, -loop, TimeSpan.FromSeconds(ringSeconds));
                spin.RepeatBehavior = RepeatBehavior.Forever;
                ring.BeginAnimation(Shape.StrokeDashOffsetProperty, spin);
            }

            this.ringsRunning = true;
        }

        private void StopRings()
        {
            foreach (Shape ring in this.rings)
            {
                ring.BeginAnimation(Shape.StrokeDashOffsetProperty, null);
            }

            this.ringsRunning = false;
        }

        private static bool IsLit(WaferRailState state)
        {
            return state == WaferRailState.Target || state == WaferRailState.Running;
        }

        // 채워 그릴 줄 — 체크 모드는 Checked, 아니면 State(Target · Running).
        private bool IsLitEntry(WaferRailEntry entry)
        {
            return this.CheckOnClick ? entry.Checked : IsLit(entry.State);
        }

        private void OnRowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Border row = sender as Border;

            if (row == null || !(row.Tag is int))
            {
                return;
            }

            int index = (int)row.Tag;
            this.focusIndex = index;
            this.RailScroll.Focus();
            this.Toggle(index);
            e.Handled = true;
        }

        // 체크 모드의 마우스 올림 — 채워지지 않은 줄만 바탕을 살짝 칠해 누를 수 있는 줄임을 보인다.
        private void OnRowMouseEnter(object sender, MouseEventArgs e)
        {
            Border row = sender as Border;

            if (row != null && row.Tag is int && !this.IsLitAt((int)row.Tag))
            {
                row.SetResourceReference(Border.BackgroundProperty, "Brush.HoverBackground");
            }
        }

        private void OnRowMouseLeave(object sender, MouseEventArgs e)
        {
            Border row = sender as Border;

            if (row != null && row.Tag is int && !this.IsLitAt((int)row.Tag))
            {
                row.Background = Brushes.Transparent;
            }
        }

        private bool IsLitAt(int index)
        {
            return index >= 0 && index < this.entries.Count && this.IsLitEntry(this.entries[index]);
        }

        // 체크 모드의 키보드 — 위 · 아래 · Home · End 로 포커스 줄을 옮기고 Space 로 그 줄의 체크를 바꾼다.
        // Space 는 누른 채 반복되는 입력을 세지 않고, 포커스 줄이 화면 밖이면(Page Up/Down 으로 넘긴 뒤) 체크는 두고 그 줄만 보여 준다.
        // Page Up/Down 은 지금처럼 스크롤한다. 보기 전용이면 손대지 않아 방향키 스크롤이 그대로다.
        private void OnRailPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!this.CheckOnClick || this.entries.Count == 0 || Keyboard.Modifiers != ModifierKeys.None)
            {
                return;
            }

            int current = this.focusIndex < 0 ? 0 : this.focusIndex;

            if (e.Key == Key.Up || e.Key == Key.Down)
            {
                this.MoveFocus(this.focusIndex < 0 ? 0 : current + (e.Key == Key.Up ? -1 : 1));
                e.Handled = true;
            }
            else if (e.Key == Key.Home || e.Key == Key.End)
            {
                this.MoveFocus(e.Key == Key.Home ? 0 : this.entries.Count - 1);
                e.Handled = true;
            }
            else if (e.Key == Key.Space)
            {
                e.Handled = true;

                if (e.IsRepeat)
                {
                    return;
                }

                if (!this.IsRowInView(current))
                {
                    this.MoveFocus(current);
                    return;
                }

                // 다시 그린 뒤에 그 줄을 보이게 한다 — 먼저 보이게 하면 다시 그리며 되돌린 스크롤 위치가 덮는다.
                this.focusIndex = current;
                this.Toggle(current);
                this.MoveFocus(current);
            }
        }

        // 줄의 가운데가 스크롤 영역 안에 있으면 보이는 줄이다.
        private bool IsRowInView(int index)
        {
            if (index < 0 || index >= this.RowHost.Children.Count)
            {
                return false;
            }

            FrameworkElement row = this.RowHost.Children[index] as FrameworkElement;

            if (row == null || !row.IsDescendantOf(this.RailScroll))
            {
                return false;
            }

            double middle = row.TransformToAncestor(this.RailScroll).Transform(new Point(0d, row.ActualHeight / 2d)).Y;
            return middle >= 0d && middle <= this.RailScroll.ViewportHeight;
        }

        // 목록에 키보드 포커스가 들어오면 첫 줄(또는 마지막으로 머문 줄)에 포커스 테두리를 보이고, 나가면 감춘다.
        private void OnRailFocusWithinChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.CheckOnClick && this.RailScroll.IsKeyboardFocusWithin && this.focusIndex < 0 && this.entries.Count > 0)
            {
                this.focusIndex = 0;
            }

            this.UpdateFocusFrames();
        }

        private void MoveFocus(int index)
        {
            this.focusIndex = Math.Max(0, Math.Min(this.entries.Count - 1, index));
            this.UpdateFocusFrames();

            if (this.focusIndex < this.focusFrames.Count)
            {
                Border frame = this.focusFrames[this.focusIndex];

                // 스크롤 영역이 한 줄보다 낮으면 줄 전체 대신 줄 가운데를 보이게 한다 — IsRowInView 가 보는 자리라,
                // 줄 위쪽만 보이면 Space 가 체크를 바꾸지 못하고 계속 보여 주기만 한다.
                if (this.RailScroll.ViewportHeight > 0d && this.RailScroll.ViewportHeight < frame.ActualHeight)
                {
                    double band = Math.Min(this.RailScroll.ViewportHeight, frame.ActualHeight);
                    frame.BringIntoView(new Rect(0d, (frame.ActualHeight - band) / 2d, frame.ActualWidth, band));
                }
                else
                {
                    frame.BringIntoView();
                }
            }
        }

        private void UpdateFocusFrames()
        {
            for (int index = 0; index < this.focusFrames.Count; index++)
            {
                this.ApplyFocusFrame(this.focusFrames[index], index);
            }
        }

        private void ApplyFocusFrame(Border frame, int index)
        {
            if (index == this.focusIndex && this.RailScroll.IsKeyboardFocusWithin)
            {
                frame.SetResourceReference(Border.BorderBrushProperty, "Brush.FocusBorder");
            }
            else
            {
                frame.BorderBrush = Brushes.Transparent;
            }
        }

        private void Toggle(int index)
        {
            if (index < 0 || index >= this.entries.Count)
            {
                return;
            }

            WaferRailEntry entry = this.entries[index];
            entry.Checked = !entry.Checked;
            this.RebuildKeepingOffset();
            this.RaiseCheckedChanged();
        }

        private void SetAllChecked(bool value)
        {
            bool changed = false;

            foreach (WaferRailEntry entry in this.entries)
            {
                if (entry.Checked != value)
                {
                    entry.Checked = value;
                    changed = true;
                }
            }

            if (!changed)
            {
                return;
            }

            this.RebuildKeepingOffset();
            this.RaiseCheckedChanged();
        }

        // 체크가 바뀌어 다시 그릴 때 스크롤 위치를 지킨다 — 체크 모드는 칸 폭이 체크와 무관해 줄 높이 · 폭이 그대로다.
        private void RebuildKeepingOffset()
        {
            double offset = this.RailScroll.VerticalOffset;
            this.Rebuild();
            this.RailScroll.ScrollToVerticalOffset(offset);
        }

        private void RaiseCheckedChanged()
        {
            EventHandler handler = this.CheckedChanged;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private double Number(string key)
        {
            object value = this.TryFindResource(key);
            return value is double ? (double)value : 0d;
        }

        private CornerRadius Radius(string key)
        {
            object value = this.TryFindResource(key);
            return value is CornerRadius ? (CornerRadius)value : new CornerRadius(0);
        }

        // 목록 전체에서 칸을 둘지 — 한 줄이라도 값이 있으면 모든 줄에 그 칸 폭을 둔다. 체크 모드는 상태 글자 칸을 늘 둔다
        // (체크 0개로 시작해도 체크하면 그 자리에 글자가 나오게).
        private sealed class RailColumns
        {
            internal bool Side { get; private set; }

            internal bool SecondLine { get; private set; }

            internal bool Code { get; private set; }

            internal bool Tag { get; private set; }

            internal bool State { get; private set; }

            internal static RailColumns Of(IEnumerable<WaferRailEntry> rows, bool checkMode)
            {
                RailColumns columns = new RailColumns();
                columns.State = checkMode;

                foreach (WaferRailEntry row in rows)
                {
                    columns.Side = columns.Side || !string.IsNullOrEmpty(row.SideTop) || !string.IsNullOrEmpty(row.SideBottom);
                    columns.SecondLine = columns.SecondLine || !string.IsNullOrEmpty(row.Code) || !string.IsNullOrEmpty(row.Text);
                    columns.Code = columns.Code || !string.IsNullOrEmpty(row.Code);
                    columns.Tag = columns.Tag || !string.IsNullOrEmpty(row.Tag);
                    columns.State = columns.State || IsLit(row.State);
                }

                return columns;
            }
        }
    }
}
