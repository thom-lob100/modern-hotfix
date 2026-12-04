using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Modern.Lab.Controls.Wpf.Common;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 같은 값 세로 셀 병합(MergeCells) 담당 — 현재 뷰 순서에서 연속으로 같은
    /// 값인 구간을 **실제 스팬 셀**(불투명 표면 + 구간 세로 중앙 값)로 그리드
    /// 위 오버레이 캔버스에 그린다. WPF DataGrid는 셀 스팬을 지원하지 않으므로
    /// 셀을 조작하는 대신 위에 덮는다 — FarPoint/엑셀 병합과 같은 시각이 된다.
    ///
    /// 좌표는 "행 높이 × 인덱스 − 세로 스크롤 오프셋"의 순수 계산이다(행 높이
    /// 균일 + 픽셀 단위 스크롤 전제) — 행 실체화(가상화)와 무관하게 항상 옳고,
    /// 구간이 화면보다 길어도 값은 구간 전체의 세로 중앙에 위치한다(엑셀과
    /// 동일하게 스크롤을 따라간다). 컬럼 폭/가로 스크롤/고정(Frozen) 구간
    /// 동기화는 그룹 헤더·집계 푸터 스트립과 같은 문법을 쓴다.
    ///
    /// 표시 전용 원칙: 클릭/선택/복사/엑셀 내보내기는 행 단위 그대로다
    /// (오버레이는 IsHitTestVisible=false). 선택된 행과 마우스가 올라간 행은 스팬 셀 안에서도
    /// 그 행 높이의 띠로 보여 행 하이라이트가 병합 칸을 가로질러 이어지고(글자는 구간 가운데 그대로),
    /// 병합 구간의 모든 행이 선택되면 스팬 셀 전체를 선택색으로 칠한다(2026-10-30 — 전에는 일부
    /// 선택과 hover 가 스팬에 가려 행 하이라이트가 끊겨 보였다).
    ///
    /// 스팬 글자는 그 아래 셀과 같은 글자(Format · 셀 문화권)이고, 찾기 바가 열려 있으면 셀과 같은 찾기
    /// 강조(일치 노랑 · 지금 일치 주황)를 그린다 — 스팬이 셀을 덮어 셀의 강조가 보이지 않기 때문이다.
    ///
    /// 병합 키(2026-11-22): 그리드에 병합 키 칸(<c>MergeKeyMemberPath</c>)이 있으면 ① 구간이 그 칸의 값이 같은 이웃 행 안에서만
    /// 이어지고(키가 빈 행 · 표시값이 빈 칸은 잇지 않는다), ② 글자 · 배지 칸만 합치며 배지 칸의 스팬은 그 칸의 셀 템플릿으로 그려
    /// 알약이 그대로 보이고(도는 테두리가 끊기지 않게 스팬을 다시 쓴다), ③ 고른 행과 키가 같은 이웃 행을
    /// 옅은 선택색으로 칠하고 그 묶음의 왼쪽 끝에 액센트 막대를 세운다(2026-11-26 — 어느 칸을 눌렀든 같다. 고른 행은 선택색 그대로이고
    /// 묶음의 병합 칸은 옅은 바탕 위로 고른 행 높이의 선택색 띠가 이어진다. 선택은 그 행 하나 그대로다), ④ 줄 사이 선을 키가 바뀌는 자리에만 그린다 — 그리드가 줄마다 그리던 옅은 선을
    /// 끄고(병합 칸이 있을 때) 이 오버레이가 키 경계에만 머리글 · 테두리와 같은 진한 선을 긋는다. 병합 키가 없으면 넷 다 꺼져 있다.
    ///
    /// 묶음 경계 세로선(2026-11-23): 그리드의 <c>ShowHeaderGroupLines</c> 가 켜져 있으면 머리글 묶음(<c>HeaderGroup</c>)이 바뀌는 칸 경계마다
    /// 머리글 아래부터 마지막 줄 아래까지 세로선(머리글 · 테두리와 같은 진한 선)을 긋는다 — 스팬 위에 놓여 병합 칸에서도 끊기지 않는다.
    /// 병합 칸이 없는 그리드에서도 선다(그때 이 오버레이는 세로선만 그린다 — 병합 · 키 경계 선 · 강조는 병합 칸이 있을 때만이다).
    /// </summary>
    internal sealed class GridCellMergeController
    {
        private readonly DataGrid grid;
        private readonly Canvas canvas;
        private readonly FrameworkElement resourceSource;
        private readonly Func<double> widthRatioGetter;
        private readonly Func<IList<ModernDataGridColumn>> definitionsProvider;
        private readonly Func<string> mergeKeyProvider;
        private readonly Func<bool> groupLinesProvider;
        private readonly Action<int, int, int, int> highlightChanged;

        // 머리글 칸의 실제 자리와 계산한 자리가 이보다 크게 다르면 배치가 아직 따라오지 않은 것으로 보고 계산한 자리를 쓴다.
        private const double HeaderEdgeTolerance = 1.5d;

        // 강조 구간의 옅은 색 — 선택색을 표면색에 이만큼 섞는다(1 이면 선택색 그대로). 고른 행의 선택색보다 옅어 고른 행이 드러난다.
        private const double GroupTint = 0.4d;

        // 강조 구간 왼쪽 끝 막대의 폭.
        private const double GroupBarWidth = 3d;

        // 병합 키가 있을 때 다시 쓰는 배지 스팬(칸 · 구간 → 스팬) — 내용을 새로 만들면 도는 테두리가 처음부터 다시 돈다.
        private Dictionary<string, Border> templateSpans = new Dictionary<string, Border>();

        // 지난 다시 그리기 뒤 행이 끼거나 빠졌는지 — 그러면 강조 구간이 같아 보여도 행 번호가 밀렸을 수 있어 행을 다시 칠하게 알린다.
        private bool itemsChanged;

        // 강조 구간(보이는 순서의 행 번호, 없으면 -1) — 고른 행과 키가 같은 이웃 행. 그 행들을 옅은 선택색으로 칠한다.
        private int highlightStart = -1;
        private int highlightEnd = -1;

        // 옅은 색 캐시 — 섞은 두 색이 그대로면 다시 만들지 않는다(테마를 바꾸면 두 색이 바뀌어 새로 만든다).
        private Color groupTintSurface;
        private Color groupTintSelected;
        private Brush groupTintBrush;

        // 병합이 켜진 컬럼 인덱스 목록 — 컬럼 재구성 때마다 갱신된다.
        private readonly List<int> mergeColumnIndexes = new List<int>();

        // 머리글 묶음이 바뀌는 칸 경계(경계 오른쪽 칸의 인덱스) — 컬럼 재구성 때마다 갱신된다.
        private readonly List<int> groupBoundaryIndexes = new List<int>();

        // 칸 머리글 묶음(PART_ColumnHeadersPresenter) — 세로선의 자리를 머리글 칸의 실제 자리에서 읽는다.
        private System.Windows.Controls.Primitives.DataGridColumnHeadersPresenter headersPresenter;

        // 행 표시기 — 목록 모양이 실체화된 줄의 실제 자리를 읽는다.
        private System.Windows.Controls.Primitives.DataGridRowsPresenter rowsPresenter;

        // 컬럼 폭 감시 대상 — 재구성 시 걷고 다시 건다.
        private readonly List<DataGridColumn> watchedColumns = new List<DataGridColumn>();

        private ScrollViewer scrollViewer;
        private bool updateQueued;
        private bool detached;

        // 편집 중인 병합 컬럼 인덱스 (-1 = 없음) — 편집기가 오버레이에 가리지
        // 않도록 그 컬럼의 스팬 셀을 잠시 걷는다.
        private int editingColumnIndex = -1;

        // 찾기 강조 — 찾기 바의 검색어(닫혀 있으면 빈 값)와 지금 일치(행 항목 + 컬럼).
        private string findKeyword = string.Empty;
        private object findCurrentItem;
        private DataGridColumn findCurrentColumn;

        // 마우스가 올라간 행 항목(없으면 null) — 그 행의 띠를 스팬 셀에 그린다.
        private object hoveredItem;

        // 묶음 띠(RowBandMembers) — 줄 위에 띠가 선 그리드는 그 줄이 띠 높이만큼 길다. 줄마다 띠 높이를 묻는 함수와,
        // 이번 배치에서 셈한 "그 줄까지의 띠 높이 합"(그 줄 위의 띠 포함, 띠가 없으면 null — 줄 번호 × 줄 높이 그대로).
        private readonly Func<bool> hasBandsProvider;
        private readonly Func<int, double> bandHeightAbove;
        private double[] bandPrefix;

        // 목록 모양(GridLook.List, 2026-12-04) — 병합 칸이 없어도 고른 줄의 묶음(병합 키가 같은 이웃 줄, 한 줄짜리 포함)을 강조 구간으로
        // 잡아 줄마다 막대 조각을 그리고, 키 경계 선 대신 띠가 선 줄의 앞 줄 아래에 띠의 두꺼운 위쪽 선을 그린다.
        private readonly Func<bool> listLook;

        // 목록 모양의 묶음 막대 폭 · 줄 아래 선(막대가 덮지 않는 한 픽셀). 띠 위쪽 선의 두께는 머리글 아래 선과 같은 토큰이다.
        private const double ListBarWidth = 4d;
        private const double ListRowLine = 1d;

        // 띠 위쪽 선의 두께 — 머리글 아래 선과 같은 토큰(Size.List.BandLine).
        private double ListBandLine
        {
            get
            {
                object value = this.resourceSource.TryFindResource("Size.List.BandLine");
                return value is double ? (double)value : 0d;
            }
        }

        internal GridCellMergeController(
                DataGrid grid,
                Canvas canvas,
                FrameworkElement resourceSource,
                Func<double> widthRatioGetter,
                Func<IList<ModernDataGridColumn>> definitionsProvider,
                Func<string> mergeKeyProvider,
                Func<bool> groupLinesProvider,
                Action<int, int, int, int> highlightChanged,
                Func<bool> hasBandsProvider,
                Func<int, double> bandHeightAbove,
                Func<bool> listLook)
        {
            this.listLook = listLook;
            this.grid = grid;
            this.canvas = canvas;
            this.resourceSource = resourceSource;
            this.widthRatioGetter = widthRatioGetter;
            this.definitionsProvider = definitionsProvider;
            this.mergeKeyProvider = mergeKeyProvider;
            this.groupLinesProvider = groupLinesProvider;
            this.highlightChanged = highlightChanged;
            this.hasBandsProvider = hasBandsProvider;
            this.bandHeightAbove = bandHeightAbove;

            this.canvas.SizeChanged += delegate { this.QueueRefresh(); };
        }

        /// <summary>병합 컬럼이 하나라도 있는지 — 없으면 병합 · 키 경계 선 · 강조 경로가 즉시 반환한다.</summary>
        internal bool HasMergeColumns
        {
            get { return this.mergeColumnIndexes.Count > 0; }
        }

        /// <summary>
        /// 줄의 값이 제자리에서 바뀌면 다시 그려야 하는지 — 병합 칸이 있거나(구간 · 키 경계 선), 목록 모양이라 병합 칸 없이도 고른 줄의
        /// 묶음(병합 키)을 그릴 때.
        /// </summary>
        internal bool FollowsRowValues
        {
            get { return this.HasMergeColumns || this.IsListLook; }
        }

        // 묶음 경계 세로선을 그릴 것이 있는지 — 그리드의 속성이 켜져 있고 머리글 묶음이 바뀌는 경계가 있을 때.
        private bool HasGroupLines
        {
            get
            {
                return this.groupBoundaryIndexes.Count > 0 && this.groupLinesProvider != null && this.groupLinesProvider();
            }
        }

        // 오버레이가 그릴 것이 있는지 — 병합 칸이 있거나 묶음 경계 세로선이 켜져 있을 때, 또는 목록 모양일 때(묶음 막대 · 띠 위쪽 선).
        private bool IsActive
        {
            get { return this.HasMergeColumns || this.HasGroupLines || this.IsListLook; }
        }

        private bool IsListLook
        {
            get { return this.listLook != null && this.listLook(); }
        }

        /// <summary>그 행(보이는 순서의 번호)이 강조 구간 안인지 — 그리드가 행 바탕 · 글자색을 칠할 때 묻는다.</summary>
        internal bool IsHighlighted(int itemIndex)
        {
            return this.highlightStart >= 0 && itemIndex >= this.highlightStart && itemIndex <= this.highlightEnd;
        }

        /// <summary>
        /// 강조 구간의 바탕 — 테마의 선택색(<c>Brush.SelectedBackground</c>)을 표면색(<c>Brush.Surface</c>)에 옅게 섞은 불투명 색(2026-11-26).
        /// 불투명이라 병합 스팬이 아래 칸을 그대로 덮는다. 테마를 바꾸면 다음에 칠할 때 새 색이다.
        /// </summary>
        internal Brush GroupHighlightBrush()
        {
            Color surface = this.ColorOf("Brush.Surface", Colors.White);
            Color selected = this.ColorOf("Brush.SelectedBackground", Colors.LightBlue);

            if (this.groupTintBrush == null || surface != this.groupTintSurface || selected != this.groupTintSelected)
            {
                SolidColorBrush brush = new SolidColorBrush(Color.FromRgb(
                        Blend(surface.R, selected.R),
                        Blend(surface.G, selected.G),
                        Blend(surface.B, selected.B)));
                brush.Freeze();
                this.groupTintSurface = surface;
                this.groupTintSelected = selected;
                this.groupTintBrush = brush;
            }

            return this.groupTintBrush;
        }

        private Color ColorOf(string key, Color fallback)
        {
            SolidColorBrush brush = this.resourceSource.TryFindResource(key) as SolidColorBrush;
            return brush == null ? fallback : brush.Color;
        }

        private static byte Blend(byte surface, byte selected)
        {
            return (byte)Math.Round(surface + ((selected - surface) * GroupTint));
        }

        /// <summary>
        /// 묶음 경계 세로선을 켜고 끌 때 호출 — 칸 정의는 그대로라 병합 스팬은 걷지 않고(걷었다 다시 만들면 도는 테두리가 처음부터 다시 돈다)
        /// 다음 그리기에서 선만 더하거나 뺀다. 병합 칸이 없는 그리드는 이때 칸 폭 감시 · 스크롤 훅이 붙고, 꺼지면 감시를 떼고 선을 걷는다.
        /// </summary>
        internal void OnGroupLinesChanged()
        {
            if (this.detached)
            {
                return;
            }

            if (!this.IsActive)
            {
                this.DetachColumnWatchers();
                this.ClearSpans();
                return;
            }

            if (this.watchedColumns.Count == 0)
            {
                this.AttachColumnWatchers();
            }

            this.EnsureScrollHook();
            this.QueueRefresh();
        }

        /// <summary>ApplyColumns 후 호출 — 병합 컬럼 인덱스와 머리글 묶음 경계를 다시 수집한다.</summary>
        internal void OnColumnsRebuilt()
        {
            this.DetachColumnWatchers();
            this.mergeColumnIndexes.Clear();
            this.groupBoundaryIndexes.Clear();
            this.ClearSpans();

            IList<ModernDataGridColumn> definitions = this.definitionsProvider();

            if (definitions != null)
            {
                for (int index = 0; index < definitions.Count; index++)
                {
                    if (definitions[index].MergeCells)
                    {
                        this.mergeColumnIndexes.Add(index);
                    }

                    // 머리글 묶음이 바뀌는 경계 — 묶음 ↔ 묶음, 묶음 ↔ 묶음 없는 칸(그룹 머리글 스트립의 구간과 같은 기준).
                    if (index > 0 && GroupOf(definitions[index - 1]) != GroupOf(definitions[index]))
                    {
                        this.groupBoundaryIndexes.Add(index);
                    }
                }
            }

            if (!this.HasMergeColumns && !this.IsListLook)
            {
                this.MoveHighlight(-1, -1, false);
            }

            if (!this.IsActive)
            {
                return;
            }

            this.AttachColumnWatchers();
            this.EnsureScrollHook();
            this.QueueRefresh();
        }

        /// <summary>
        /// 병합 컬럼 셀의 편집 시작/종료 — 편집 중에는 그 컬럼의 스팬 셀을
        /// 걷어 편집기(TextBox)가 보이게 한다. columnIndex = -1이면 종료.
        /// </summary>
        internal void OnEditingColumnChanged(int columnIndex)
        {
            if (this.editingColumnIndex != columnIndex)
            {
                this.editingColumnIndex = columnIndex;
                this.QueueRefresh();
            }
        }

        /// <summary>
        /// 찾기 강조가 바뀌었다 — 검색어가 든 스팬 글자를 강조하고, 지금 일치가 그 구간이면 주황으로 그린다.
        /// </summary>
        internal void SetFindHighlight(string keyword, object currentItem, DataGridColumn currentColumn)
        {
            string normalized = keyword ?? string.Empty;

            if (normalized == this.findKeyword
                    && object.ReferenceEquals(currentItem, this.findCurrentItem)
                    && currentColumn == this.findCurrentColumn)
            {
                return;
            }

            this.findKeyword = normalized;
            this.findCurrentItem = currentItem;
            this.findCurrentColumn = currentColumn;
            this.QueueRefresh();
        }

        /// <summary>행의 hover 진입 · 이탈 — 마우스가 올라간 행이 바뀌면 스팬 셀의 띠를 다시 그린다.</summary>
        internal void OnRowHoverChanged(DataGridRow row)
        {
            object hovered = row.IsMouseOver
                    ? row.Item
                    : (object.ReferenceEquals(this.hoveredItem, row.Item) ? null : this.hoveredItem);

            if (!object.ReferenceEquals(hovered, this.hoveredItem))
            {
                this.hoveredItem = hovered;

                // 띠는 스팬에만 있다 — 병합 칸이 없으면(세로선만 그리는 그리드) 다시 그릴 것이 없다.
                if (this.HasMergeColumns)
                {
                    this.QueueRefresh();
                }
            }
        }

        /// <summary>
        /// 스팬 셀 · 선 전체를 다시 그린다 — 데이터/정렬/필터/선택/스크롤/폭/고정 칸 변화 뒤에
        /// 호출한다. 연속 호출은 렌더 프레임당 1회로 합쳐진다.
        /// </summary>
        /// <summary>그리드의 행이 끼거나 빠지거나 순서가 바뀌었다 — 다시 그리고, 강조 구간이 그대로여도 행을 다시 칠하게 알린다.</summary>
        internal void OnItemsChanged()
        {
            this.itemsChanged = true;
            this.QueueRefresh();
        }

        internal void QueueRefresh()
        {
            if (this.detached || !this.IsActive || this.updateQueued)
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
                        this.Rebuild();
                    }
                }),
                System.Windows.Threading.DispatcherPriority.Render);
        }

        // ===== 스팬 셀 배치 =====

        private void Rebuild()
        {
            Dictionary<string, Border> previous = this.templateSpans;
            this.templateSpans = new Dictionary<string, Border>();
            List<UIElement> next = new List<UIElement>();
            int oldStart = this.highlightStart;
            int oldEnd = this.highlightEnd;
            this.highlightStart = -1;
            this.highlightEnd = -1;

            this.CollectSpans(previous, next);

            // 묶음 경계 세로선은 스팬 · 키 경계 선 뒤에 더한다 — 매번 새로 만들어 캔버스의 끝에 놓이므로 다시 쓰는 스팬 위에 그려진다.
            this.CollectGroupLines(next);

            // 캔버스 갱신 — 다시 쓰는 스팬은 떼지 않고 그대로 두고(떼었다 붙이면 도는 테두리가 처음부터 다시 돈다) 나머지만 갈아 끼운다.
            HashSet<UIElement> keep = new HashSet<UIElement>(next);

            for (int index = this.canvas.Children.Count - 1; index >= 0; index--)
            {
                if (!keep.Contains(this.canvas.Children[index]))
                {
                    this.canvas.Children.RemoveAt(index);
                }
            }

            foreach (UIElement span in next)
            {
                if (((FrameworkElement)span).Parent == null)
                {
                    this.canvas.Children.Add(span);
                }
            }

            int newStart = this.highlightStart;
            int newEnd = this.highlightEnd;
            this.highlightStart = oldStart;
            this.highlightEnd = oldEnd;
            bool repaint = this.itemsChanged;
            this.itemsChanged = false;
            this.MoveHighlight(newStart, newEnd, repaint);
        }

        // 강조 구간을 옮기고, 바뀌었으면 그리드에 알린다(실체화된 행을 다시 칠한다). repaint 면 구간이 같아도 알린다 — 행이 끼거나 빠져
        // 번호가 밀린 뒤라 그 번호의 행이 바뀌었을 수 있다(강조가 아예 없으면 알리지 않는다).
        private void MoveHighlight(int start, int end, bool repaint)
        {
            if (start == this.highlightStart && end == this.highlightEnd && !(repaint && start >= 0))
            {
                return;
            }

            int oldStart = this.highlightStart;
            int oldEnd = this.highlightEnd;
            this.highlightStart = start;
            this.highlightEnd = end;

            if (this.highlightChanged != null)
            {
                this.highlightChanged(oldStart, oldEnd, start, end);
            }
        }

        private void ClearSpans()
        {
            this.canvas.Children.Clear();
            this.templateSpans.Clear();
        }

        private string MergeKeyPath()
        {
            string path = this.mergeKeyProvider == null ? null : this.mergeKeyProvider();
            return path ?? string.Empty;
        }

        // 화면에 걸친 병합 구간의 스팬을 next 에 모으고, 고른 행의 키 구간을 강조 구간으로 잡는다(this.highlightStart · End).
        private void CollectSpans(Dictionary<string, Border> previous, List<UIElement> next)
        {
            bool list = this.IsListLook;

            if ((!this.HasMergeColumns && !list) || this.grid.Items.Count == 0)
            {
                return;
            }

            IList<ModernDataGridColumn> definitions = this.definitionsProvider();

            if (definitions == null || this.scrollViewer == null)
            {
                this.EnsureScrollHook();

                if (this.scrollViewer == null)
                {
                    return;
                }
            }

            double rowHeight = this.grid.RowHeight;

            if (double.IsNaN(rowHeight) || rowHeight <= 0d)
            {
                return;
            }

            double headerHeight = double.IsNaN(this.grid.ColumnHeaderHeight)
                    ? 0d
                    : this.grid.ColumnHeaderHeight;
            double verticalOffset = this.scrollViewer.VerticalOffset;
            double viewportHeight = this.scrollViewer.ViewportHeight;
            double viewportWidth = this.scrollViewer.ViewportWidth;

            // 좌표는 행의 실제 높이로 계산한다 — 지정한 RowHeight 는 배치할 때 장치 픽셀로 반올림되므로(예: 배율 110% 에서 28 → 28.18)
            // 지정한 값으로 곱하면 아래로 내려갈수록 스팬 · 키 경계 선이 행에서 밀린다. 띠가 선 줄은 띠 높이를 더해 센다(2026-12-03).
            this.PrepareBandOffsets(this.grid.Items.Count);
            rowHeight = this.ActualRowHeight(rowHeight, verticalOffset);

            this.ClipToViewport(headerHeight, viewportWidth, viewportHeight);

            int itemCount = this.grid.Items.Count;
            int columnCount = this.grid.Columns.Count;
            int frozen = this.grid.FrozenColumnCount;

            // 현재 셀 위치 — 병합 컬럼 안에 있으면 그 구간의 스팬 셀에 현재 셀
            // 언더라인을 단다 (엑셀/DevExpress 관례: 병합 셀 전체가 현재 셀).
            int currentColumnIndex = -1;
            int currentItemIndex = -1;
            DataGridCellInfo currentCell = this.grid.CurrentCell;

            if (currentCell.IsValid && currentCell.Column != null && currentCell.Item != null)
            {
                currentColumnIndex = this.grid.Columns.IndexOf(currentCell.Column);
                currentItemIndex = this.grid.Items.IndexOf(currentCell.Item);
            }

            // 찾기의 지금 일치 위치 — 그 구간의 스팬 글자를 주황으로 강조한다.
            int findColumnIndex = -1;
            int findItemIndex = -1;

            if (this.findKeyword.Length > 0 && this.findCurrentItem != null && this.findCurrentColumn != null)
            {
                findColumnIndex = this.grid.Columns.IndexOf(this.findCurrentColumn);
                findItemIndex = this.grid.Items.IndexOf(this.findCurrentItem);
            }

            // 마우스가 올라간 행 — 그 행의 띠를 스팬 셀에 그린다.
            int hoveredIndex = this.hoveredItem == null ? -1 : this.grid.Items.IndexOf(this.hoveredItem);

            // 병합 키 — 있으면 구간이 키가 같은 행 안에서만 이어지고, 고른 행과 키가 같은 이웃 행 전부가 강조 구간이 된다
            // (2026-11-25 — 어느 칸을 눌렀든 같다. 전에는 현재 칸이 든 병합 구간만이었다). 선택은 그 행 하나 그대로이고,
            // 키가 빈 행은 그 행 하나다. 여러 행을 고르면(Ctrl · Shift) 고른 행만 칠한다.
            // 목록 모양은 병합 키가 없어도, 묶음이 한 줄이어도 고른 줄(의 묶음)이 강조 구간이다 — 막대가 그 줄들 왼쪽에 선다.
            string keyPath = this.MergeKeyPath();
            int selectedIndex = (keyPath.Length > 0 || list) && this.grid.SelectedItems.Count == 1 ? this.grid.SelectedIndex : -1;

            if (selectedIndex >= 0 && selectedIndex < itemCount)
            {
                int from = selectedIndex;
                int to = selectedIndex;

                if (keyPath.Length > 0)
                {
                    this.FindRun(keyPath, keyPath, selectedIndex, itemCount, out from, out to);
                }

                if (to > from || list)
                {
                    this.highlightStart = from;
                    this.highlightEnd = to;
                }
            }

            CultureInfo culture = GridFindController.CellCultureOf(this.grid);

            // 컬럼 왼쪽 경계 누적 폭.
            double[] lefts = new double[columnCount + 1];

            for (int index = 0; index < columnCount; index++)
            {
                lefts[index + 1] = lefts[index] + this.grid.Columns[index].ActualWidth;
            }

            double frozenWidth = lefts[Math.Min(frozen, columnCount)];

            // 화면에 걸치는 행 범위 — 이 범위와 겹치는 병합 구간만 그린다.
            int firstVisible;
            int lastVisible;
            this.VisibleRange(verticalOffset, viewportHeight, rowHeight, itemCount, out firstVisible, out lastVisible);

            foreach (int columnIndex in this.mergeColumnIndexes)
            {
                if (columnIndex >= columnCount || columnIndex >= definitions.Count
                        || columnIndex == this.editingColumnIndex)
                {
                    continue;
                }

                ModernDataGridColumn definition = definitions[columnIndex];
                string path = definition.DataPropertyName;

                // 병합 키가 있으면 글자 · 배지 칸만 합친다(체크 · 버튼 · 콤보 · 스피너 · 링크는 줄마다 제 칸이다).
                if (keyPath.Length > 0 && !IsMergeableKind(definition.Kind))
                {
                    continue;
                }

                // 병합 키가 있고 배지 칸이면 스팬을 그 칸의 셀 템플릿으로 그린다 — 알약 · 도는 테두리가 그대로 보인다.
                DataGridTemplateColumn templateColumn = keyPath.Length > 0 && definition.Kind == GridColumnKind.Badge
                        ? this.grid.Columns[columnIndex] as DataGridTemplateColumn
                        : null;
                DataTemplate template = templateColumn == null ? null : templateColumn.CellTemplate;

                double columnLeft = lefts[columnIndex];
                double columnWidth = lefts[columnIndex + 1] - columnLeft;

                if (columnIndex >= frozen)
                {
                    columnLeft = columnLeft - this.scrollViewer.HorizontalOffset;
                }

                if (columnLeft + columnWidth <= (columnIndex >= frozen ? frozenWidth : 0d)
                        || columnLeft >= viewportWidth)
                {
                    continue;
                }

                int index = firstVisible;

                while (index <= lastVisible)
                {
                    object value = MemberPathReader.Read(this.grid.Items[index], path);

                    // 구간 경계 탐색 — 위쪽은 화면 밖까지 거슬러 올라가야 구간
                    // 전체 높이(값의 세로 중앙 위치)가 맞는다.
                    int runStart;
                    int runEnd;
                    this.FindRun(path, keyPath, index, itemCount, out runStart, out runEnd);

                    int runLength = runEnd - runStart + 1;

                    if (runLength > 1)
                    {
                        double top = headerHeight + this.RowTop(runStart, rowHeight) - verticalOffset;
                        bool isCurrent = columnIndex == currentColumnIndex
                                && currentItemIndex >= runStart
                                && currentItemIndex <= runEnd;
                        bool isFindCurrent = columnIndex == findColumnIndex
                                && findItemIndex >= runStart
                                && findItemIndex <= runEnd;

                        // 높이 -1: 구간 아래 경계의 행 구분선은 남긴다 (구간 위
                        // 경계 선은 이전 행이 그린 것이 그대로 보인다).
                        // 배지 스팬은 같은 칸 · 같은 구간 · 같은 첫 행이면 앞서 만든 것을 다시 쓴다.
                        object firstItem = this.grid.Items[runStart];
                        Border reuse = null;
                        string spanKey = null;

                        // 글자만 보이고 테두리가 돌지 않는 배지는 띠에 따라 두 겹으로 다시 그려야 해 다시 쓰지 않는다. 테두리가 도는 행은
                        // 다시 만들면 회전이 처음부터 다시 시작하므로 그대로 쓴다(2026-12-01, 코덱스 8cca7740 검토).
                        if (template != null && !NeedsBandLayer(definition, firstItem))
                        {
                            spanKey = columnIndex.ToString(CultureInfo.InvariantCulture)
                                    + ":" + runStart.ToString(CultureInfo.InvariantCulture)
                                    + ":" + runEnd.ToString(CultureInfo.InvariantCulture);

                            if (previous.TryGetValue(spanKey, out reuse) && !IsSpanFor(reuse, firstItem, template))
                            {
                                reuse = null;
                            }
                        }

                        Border span = this.BuildSpanCell(
                                definition, value, columnLeft, top,
                                columnWidth, this.RowTop(runEnd, rowHeight) + rowHeight - this.RowTop(runStart, rowHeight) - 1d,
                                columnIndex >= frozen ? frozenWidth : 0d,
                                runStart, runEnd, isCurrent, isFindCurrent, culture,
                                rowHeight, Math.Max(runStart, firstVisible), Math.Min(runEnd, lastVisible), hoveredIndex,
                                reuse, template, firstItem);

                        if (spanKey != null)
                        {
                            this.templateSpans[spanKey] = span;
                        }

                        next.Add(span);
                    }

                    index = runEnd + 1;
                }
            }

            // 키 경계 선 — 병합 키가 있으면 줄 사이 선은 키가 바뀌는 자리(와 마지막 줄 아래)에만 긋는다.
            // 스팬은 구간의 마지막 한 줄(1px)을 남기고 키 경계를 넘지 않으므로 선이 스팬에 가리지 않는다.
            // 목록 모양은 그리드가 줄마다 옅은 선을 긋고 묶음은 띠가 가르므로 키 경계 선이 없다.
            if (keyPath.Length > 0 && !list)
            {
                double lineWidth = Math.Max(0d, Math.Min(viewportWidth, lefts[columnCount] - this.scrollViewer.HorizontalOffset));
                Brush lineBrush = (Brush)this.resourceSource.FindResource("Brush.Border");

                for (int rowIndex = firstVisible; rowIndex <= lastVisible; rowIndex++)
                {
                    if (!this.IsKeyBoundaryAfter(rowIndex, keyPath, itemCount))
                    {
                        continue;
                    }

                    System.Windows.Shapes.Rectangle line = new System.Windows.Shapes.Rectangle();
                    line.Width = lineWidth;
                    line.Height = 1d;
                    line.Fill = lineBrush;
                    line.SnapsToDevicePixels = true;
                    line.IsHitTestVisible = false;
                    Canvas.SetLeft(line, 0d);
                    Canvas.SetTop(line, headerHeight + this.RowTop(rowIndex, rowHeight) + rowHeight - verticalOffset - 1d);
                    next.Add(line);
                }
            }

            // 목록 모양의 묶음 막대와 띠 위쪽 선 — 화면에 실체화된 줄의 실제 자리에 그린다. 줄 번호 × 줄 높이로 셈한 자리는, 띠 때문에 줄
            // 높이가 서로 다른 목록에서 한 번도 실체화되지 않은 줄을 건너뛰어 스크롤하면 스크롤 값(가상화가 어림한 높이의 합)과 어긋난다 —
            // 막대와 선이 줄 가운데를 지나갔다(2026-12-04).
            if (list)
            {
                this.CollectListMarks(next, viewportWidth);
            }

            // 묶음 막대 — 강조 구간의 왼쪽 끝(보이는 영역의 왼쪽)에 그 구간 높이의 액센트 막대를 세운다(2026-11-26).
            // 구간 아래 1px 은 키 경계 선 자리라 남긴다.
            if (!list && this.highlightStart >= 0 && this.highlightEnd >= firstVisible && this.highlightStart <= lastVisible)
            {
                System.Windows.Shapes.Rectangle bar = new System.Windows.Shapes.Rectangle();
                bar.Width = GroupBarWidth;
                bar.Height = Math.Max(0d, this.RowTop(this.highlightEnd, rowHeight) + rowHeight - this.RowTop(this.highlightStart, rowHeight) - 1d);
                bar.Fill = (Brush)this.resourceSource.FindResource("Brush.Accent");
                bar.SnapsToDevicePixels = true;
                bar.IsHitTestVisible = false;
                Canvas.SetLeft(bar, 0d);
                Canvas.SetTop(bar, headerHeight + this.RowTop(this.highlightStart, rowHeight) - verticalOffset);
                next.Add(bar);
            }
        }

        // 목록 모양 — 실체화된 줄마다: 강조 구간의 줄이면 칸 왼쪽 끝에 막대 조각을 세우고, 띠가 선 줄이면
        // 띠 바로 위 두 픽셀(앞 줄의 옅은 선과 바탕 한 픽셀 자리)을 띠 선 색으로 덮는다. 첫 줄의 띠는 머리글의 아래 선이 그 자리다.
        // 띠는 보이는 폭 전체라 선도 가로 스크롤과 무관하게 전체 폭이다.
        private void CollectListMarks(List<UIElement> next, double viewportWidth)
        {
            Brush barBrush = (Brush)this.resourceSource.FindResource("Brush.Accent");
            Brush bandBrush = (Brush)this.resourceSource.FindResource("Brush.List.BandLine");
            double lineThickness = this.ListBandLine;

            foreach (DataGridRow row in this.RealizedRows())
            {
                int index = row.GetIndex();

                if (index < 0 || !row.IsVisible)
                {
                    continue;
                }

                double top = row.TranslatePoint(new Point(0d, 0d), this.canvas).Y;
                double band = this.BandAt(index);

                if (band > 0d && index > 0)
                {
                    System.Windows.Shapes.Rectangle bandLine = new System.Windows.Shapes.Rectangle();
                    bandLine.Width = Math.Max(0d, viewportWidth);
                    bandLine.Height = lineThickness;
                    bandLine.Fill = bandBrush;
                    bandLine.SnapsToDevicePixels = true;
                    bandLine.IsHitTestVisible = false;
                    Canvas.SetLeft(bandLine, 0d);
                    Canvas.SetTop(bandLine, top - lineThickness);
                    next.Add(bandLine);
                }

                if (this.highlightStart >= 0 && index >= this.highlightStart && index <= this.highlightEnd)
                {
                    System.Windows.Shapes.Rectangle piece = new System.Windows.Shapes.Rectangle();
                    piece.Width = ListBarWidth;

                    // 묶음 안에서 다음 줄로 이어지는 줄은 줄 아래 선(1px)까지 덮어 막대가 첫 줄부터 끝 줄까지 끊기지 않는다(2026-12-04 사용자
                    // "한줄로 이어줘" — 시안은 줄마다 1px 틈이 있다). 묶음의 끝 줄과 바로 아래에 띠가 서는 줄은 아래 선을 덮지 않는다.
                    // 조각은 그 줄의 칸 자리(칸 표시기)에 세운다 — 줄에는 칸 말고도 위의 띠(여러 단일 수 있다)와 아래의 펼침 내용이 들어 있어,
                    // 줄 높이에서 다른 줄의 높이를 빼 어림하면 줄을 펼쳤을 때 조각이 펼친 내용 쪽으로 밀리고, 띠 수가 줄마다 다르면 배율이
                    // 100%가 아닐 때 한 픽셀 어긋났다(2026-12-04, 코덱스 b40963c2 검토). 이어지는 조각은 줄의 아래 끝(= 다음 줄의 시작)까지라
                    // 펼친 내용 옆으로도 이어지고, 끝나는 조각은 칸의 아래 선 앞까지다.
                    bool continues = index < this.highlightEnd && this.BandAt(index + 1) <= 0d;
                    FrameworkElement cells = FindCells(row, 3);
                    double pieceTop = cells == null ? top + band : cells.TranslatePoint(new Point(0d, 0d), this.canvas).Y;
                    double cellsBottom = cells == null ? top + row.ActualHeight : pieceTop + cells.ActualHeight;
                    double bottom = continues ? top + row.ActualHeight : cellsBottom - ListRowLine;
                    piece.Height = Math.Max(0d, bottom - pieceTop);
                    piece.Fill = barBrush;
                    piece.SnapsToDevicePixels = true;
                    piece.IsHitTestVisible = false;
                    Canvas.SetLeft(piece, 0d);
                    Canvas.SetTop(piece, pieceTop);
                    next.Add(piece);
                }
            }
        }

        // 줄의 칸 표시기 — 줄 템플릿(테두리 → 격자)의 자식이다. 띠 · 펼침 내용 안으로는 들어가지 않는다.
        private static System.Windows.Controls.Primitives.DataGridCellsPresenter FindCells(DependencyObject root, int depth)
        {
            int count = VisualTreeHelper.GetChildrenCount(root);

            for (int index = 0; index < count; index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, index);
                System.Windows.Controls.Primitives.DataGridCellsPresenter cells =
                        child as System.Windows.Controls.Primitives.DataGridCellsPresenter;

                if (cells != null)
                {
                    return cells;
                }

                if (depth <= 1 || child is GridRowBandElement || child is System.Windows.Controls.Primitives.DataGridDetailsPresenter)
                {
                    continue;
                }

                cells = FindCells(child, depth - 1);

                if (cells != null)
                {
                    return cells;
                }
            }

            return null;
        }

        // 화면에 실체화된 줄 — 행 표시기(DataGridRowsPresenter)의 자식이다. 표시기는 한 번 찾아 둔다.
        private IEnumerable<DataGridRow> RealizedRows()
        {
            if (this.rowsPresenter == null)
            {
                this.rowsPresenter = FindRowsPresenter(this.grid);
            }

            List<DataGridRow> rows = new List<DataGridRow>();

            if (this.rowsPresenter != null)
            {
                foreach (UIElement child in this.rowsPresenter.Children)
                {
                    DataGridRow row = child as DataGridRow;

                    if (row != null)
                    {
                        rows.Add(row);
                    }
                }
            }

            return rows;
        }

        private static System.Windows.Controls.Primitives.DataGridRowsPresenter FindRowsPresenter(DependencyObject root)
        {
            int count = VisualTreeHelper.GetChildrenCount(root);

            for (int index = 0; index < count; index++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, index);
                System.Windows.Controls.Primitives.DataGridRowsPresenter presenter =
                        child as System.Windows.Controls.Primitives.DataGridRowsPresenter ?? FindRowsPresenter(child);

                if (presenter != null)
                {
                    return presenter;
                }
            }

            return null;
        }

        // 오버레이가 헤더/스크롤바 위를 덮지 않게 데이터 뷰포트로 클리핑한다.
        private void ClipToViewport(double headerHeight, double viewportWidth, double viewportHeight)
        {
            RectangleGeometry clip = new RectangleGeometry(
                    new Rect(0d, headerHeight, Math.Max(0d, viewportWidth), Math.Max(0d, viewportHeight)));
            clip.Freeze();
            this.canvas.Clip = clip;
        }

        // 묶음 경계 세로선 — 머리글 묶음이 바뀌는 칸 경계마다 머리글 아래부터 마지막 줄 아래까지 긋는다(경계 왼쪽 칸의 오른쪽 끝 1px —
        // 칸 머리글의 구분선과 같은 자리). 첫 칸의 왼쪽 · 마지막 칸의 오른쪽에는 긋지 않고, 줄이 없으면 긋지 않는다.
        private void CollectGroupLines(List<UIElement> next)
        {
            if (!this.HasGroupLines || this.grid.Items.Count == 0)
            {
                return;
            }

            if (this.scrollViewer == null)
            {
                this.EnsureScrollHook();

                if (this.scrollViewer == null)
                {
                    return;
                }
            }

            double rowHeight = this.grid.RowHeight;

            if (double.IsNaN(rowHeight) || rowHeight <= 0d)
            {
                return;
            }

            double headerHeight = double.IsNaN(this.grid.ColumnHeaderHeight)
                    ? 0d
                    : this.grid.ColumnHeaderHeight;
            double verticalOffset = this.scrollViewer.VerticalOffset;
            double horizontalOffset = this.scrollViewer.HorizontalOffset;
            double viewportHeight = this.scrollViewer.ViewportHeight;
            double viewportWidth = this.scrollViewer.ViewportWidth;

            this.PrepareBandOffsets(this.grid.Items.Count);
            rowHeight = this.ActualRowHeight(rowHeight, verticalOffset);
            this.ClipToViewport(headerHeight, viewportWidth, viewportHeight);

            // 선의 아래 끝 — 마지막 줄의 아래 끝(줄이 뷰포트보다 많으면 뷰포트 끝). 띠가 선 줄은 띠 높이를 더한다.
            double height = Math.Min(viewportHeight, this.RowTop(this.grid.Items.Count - 1, rowHeight) + rowHeight - verticalOffset);

            if (height <= 0d)
            {
                return;
            }

            int columnCount = this.grid.Columns.Count;
            int frozen = Math.Min(this.grid.FrozenColumnCount, columnCount);
            double[] lefts = new double[columnCount + 1];

            for (int index = 0; index < columnCount; index++)
            {
                lefts[index + 1] = lefts[index] + this.grid.Columns[index].ActualWidth;
            }

            double frozenWidth = lefts[frozen];

            // 고정 구간의 실제 오른쪽 끝 — 스크롤 구간의 선이 고정 칸 위에 걸치지 않게 이 자리와 견준다.
            double frozenEdge = frozen > 0 ? this.HeaderRightEdge(frozen - 1, frozenWidth) : 0d;
            Brush lineBrush = (Brush)this.resourceSource.FindResource("Brush.Border");

            foreach (int boundary in this.groupBoundaryIndexes)
            {
                if (boundary >= columnCount)
                {
                    continue;
                }

                // 경계 왼쪽 칸이 스크롤 구간이면 가로 오프셋만큼 밀린다. 계산한 자리가 화면에서 멀리 벗어났으면 머리글을 찾지 않고 건너뛴다.
                bool scrolls = boundary - 1 >= frozen;
                double computed = scrolls ? lefts[boundary] - horizontalOffset : lefts[boundary];

                if (computed < 1d - HeaderEdgeTolerance || computed - 1d > viewportWidth + HeaderEdgeTolerance
                        || (scrolls && computed - 1d < frozenWidth - HeaderEdgeTolerance))
                {
                    continue;
                }

                // 보일지는 실제 자리로 정한다(계산한 자리는 배치와 1픽셀까지 다를 수 있다) — 선(폭 1px)이 뷰포트 밖이거나,
                // 스크롤 구간의 선이 고정 구간에 걸치면 긋지 않는다. 뷰포트 끝에 걸친 선은 캔버스 클립이 자른다.
                double edge = this.HeaderRightEdge(boundary - 1, computed);

                if (edge < 1d || edge - 1d >= viewportWidth || (scrolls && edge - 1d < frozenEdge - 0.01d))
                {
                    continue;
                }

                System.Windows.Shapes.Rectangle line = new System.Windows.Shapes.Rectangle();
                line.Width = 1d;
                line.Height = height;
                line.Fill = lineBrush;
                line.SnapsToDevicePixels = true;
                line.IsHitTestVisible = false;
                Canvas.SetLeft(line, edge - 1d);
                Canvas.SetTop(line, headerHeight);
                next.Add(line);
            }
        }

        // 그 칸 머리글의 오른쪽 끝(캔버스 좌표). 배치는 칸마다 장치 픽셀로 반올림되므로(UseLayoutRounding) 누적 폭으로 계산한 자리는
        // 배율이 딱 떨어지지 않을 때(125% 등) 머리글 구분선 · 셀 경계와 1픽셀 어긋날 수 있다 — 머리글 칸이 실체화돼 있고 배치가 끝났으면
        // 그 실제 자리를 쓰고, 없거나 계산과 크게 다르면(배치가 아직 따라오지 않았다) 계산한 자리를 쓴다.
        private double HeaderRightEdge(int columnIndex, double computed)
        {
            if (this.headersPresenter == null && this.scrollViewer != null && this.scrollViewer.Template != null)
            {
                this.headersPresenter = this.scrollViewer.Template.FindName("PART_ColumnHeadersPresenter", this.scrollViewer)
                        as System.Windows.Controls.Primitives.DataGridColumnHeadersPresenter;
            }

            if (this.headersPresenter == null)
            {
                return computed;
            }

            System.Windows.Controls.Primitives.DataGridColumnHeader header =
                    this.headersPresenter.ItemContainerGenerator.ContainerFromIndex(columnIndex)
                            as System.Windows.Controls.Primitives.DataGridColumnHeader;

            if (header == null || header.Column != this.grid.Columns[columnIndex]
                    || !header.IsArrangeValid || !header.IsVisible || header.ActualWidth <= 0d)
            {
                return computed;
            }

            double actual = header.TranslatePoint(new Point(header.ActualWidth, 0d), this.canvas).X;
            return Math.Abs(actual - computed) <= HeaderEdgeTolerance ? actual : computed;
        }

        private static string GroupOf(ModernDataGridColumn definition)
        {
            return definition == null || definition.HeaderGroup == null ? string.Empty : definition.HeaderGroup;
        }

        // 그 칸의 index 행이 속한 병합 구간 — 값이 같은 이웃 행을 위아래로 잇는다. 병합 키가 있으면 키 값이 같은 행 안에서만 잇고,
        // 키가 빈 행과 표시값이 빈 칸은 잇지 않는다(그 행 하나가 구간이다).
        private void FindRun(string path, string keyPath, int index, int itemCount, out int runStart, out int runEnd)
        {
            object value = MemberPathReader.Read(this.grid.Items[index], path);
            object key = keyPath.Length == 0 ? null : MemberPathReader.Read(this.grid.Items[index], keyPath);
            runStart = index;
            runEnd = index;

            if (keyPath.Length > 0 && (IsBlank(value) || IsBlank(key)))
            {
                return;
            }

            while (runStart > 0 && this.IsSameRun(runStart - 1, path, value, keyPath, key))
            {
                runStart--;
            }

            while (runEnd < itemCount - 1 && this.IsSameRun(runEnd + 1, path, value, keyPath, key))
            {
                runEnd++;
            }
        }

        private bool IsSameRun(int index, string path, object value, string keyPath, object key)
        {
            object item = this.grid.Items[index];

            return AreMergeValuesEqual(MemberPathReader.Read(item, path), value)
                    && (keyPath.Length == 0 || AreMergeValuesEqual(MemberPathReader.Read(item, keyPath), key));
        }

        // 행의 실제 높이 — 화면에 실체화된 행의 높이를 쓰고, 없으면 배치와 같은 반올림(장치 픽셀)을 계산한다.
        private double ActualRowHeight(double nominal, double verticalOffset)
        {
            int guess = Math.Max(0, (int)Math.Floor((verticalOffset - this.BandTotal()) / nominal));

            for (int step = 0; step <= 3; step++)
            {
                DataGridRow row = this.grid.ItemContainerGenerator.ContainerFromIndex(guess + step) as DataGridRow;
                double band = this.BandAt(guess + step);

                if (row != null && row.ActualHeight - band > 0d)
                {
                    return row.ActualHeight - band;
                }
            }

            PresentationSource source = PresentationSource.FromVisual(this.grid);
            double scale = source == null || source.CompositionTarget == null
                    ? 1d
                    : source.CompositionTarget.TransformToDevice.M22;
            double rounded = scale > 0d ? Math.Round(nominal * scale) / scale : nominal;
            return rounded > 0d ? rounded : nominal;
        }

        // 줄 자리 준비 — 띠가 선 줄이 있으면 줄마다 그 줄까지의 띠 높이 합(그 줄 위의 띠 포함)을 적어 둔다. 없으면 비워 둔다.
        private void PrepareBandOffsets(int itemCount)
        {
            this.bandPrefix = null;

            if (this.hasBandsProvider == null || this.bandHeightAbove == null || !this.hasBandsProvider() || itemCount <= 0)
            {
                return;
            }

            double[] prefix = new double[itemCount];
            double sum = 0d;

            for (int index = 0; index < itemCount; index++)
            {
                sum += this.bandHeightAbove(index);
                prefix[index] = sum;
            }

            this.bandPrefix = sum > 0d ? prefix : null;
        }

        // 줄의 칸 위쪽 자리(머리글 아래 · 스크롤 전 기준) — 줄 번호 × 줄 높이에 그 줄까지의 띠 높이를 더한다.
        private double RowTop(int index, double rowHeight)
        {
            return (index * rowHeight) + this.BandsThrough(index);
        }

        private double BandsThrough(int index)
        {
            if (this.bandPrefix == null || index < 0)
            {
                return 0d;
            }

            return this.bandPrefix[Math.Min(index, this.bandPrefix.Length - 1)];
        }

        private double BandAt(int index)
        {
            return this.BandsThrough(index) - this.BandsThrough(index - 1);
        }

        private double BandTotal()
        {
            return this.bandPrefix == null ? 0d : this.bandPrefix[this.bandPrefix.Length - 1];
        }

        // 화면에 걸친 줄 범위 — 띠가 없으면 줄 번호 × 줄 높이로 바로 셈하고, 띠가 있으면 줄의 자리(띠 포함)를 따라 찾는다.
        private void VisibleRange(double verticalOffset, double viewportHeight, double rowHeight, int itemCount, out int first, out int last)
        {
            if (this.bandPrefix == null)
            {
                first = Math.Max(0, (int)Math.Floor(verticalOffset / rowHeight));
                last = Math.Min(itemCount - 1, (int)Math.Floor((verticalOffset + viewportHeight) / rowHeight));
                return;
            }

            first = Math.Max(0, Math.Min(itemCount - 1, (int)Math.Floor((verticalOffset - this.BandTotal()) / rowHeight)));

            while (first < itemCount - 1 && this.RowTop(first, rowHeight) + rowHeight <= verticalOffset)
            {
                first++;
            }

            last = first;
            double bottom = verticalOffset + viewportHeight;

            while (last < itemCount - 1 && this.RowTop(last + 1, rowHeight) - this.BandAt(last + 1) < bottom)
            {
                last++;
            }
        }

        // 그 행 아래가 키 경계인지 — 마지막 줄이거나, 다음 줄과 키가 다르거나, 둘 중 하나의 키가 비었을 때.
        private bool IsKeyBoundaryAfter(int index, string keyPath, int itemCount)
        {
            if (index >= itemCount - 1)
            {
                return true;
            }

            object key = MemberPathReader.Read(this.grid.Items[index], keyPath);
            object nextKey = MemberPathReader.Read(this.grid.Items[index + 1], keyPath);
            return IsBlank(key) || IsBlank(nextKey) || !AreMergeValuesEqual(key, nextKey);
        }

        private static bool IsBlank(object value)
        {
            return value == null || value == DBNull.Value
                    || Convert.ToString(value, CultureInfo.InvariantCulture).Trim().Length == 0;
        }

        private static bool IsMergeableKind(GridColumnKind kind)
        {
            return kind == GridColumnKind.Text || kind == GridColumnKind.Badge;
        }

        // 다시 쓰려는 배지 스팬이 그 첫 행 · 그 템플릿으로 만든 것인지.
        private static bool IsSpanFor(Border span, object firstItem, DataTemplate template)
        {
            Grid layout = span.Child as Grid;

            if (layout == null)
            {
                return false;
            }

            foreach (UIElement child in layout.Children)
            {
                ContentPresenter presenter = child as ContentPresenter;

                if (presenter != null)
                {
                    return object.ReferenceEquals(presenter.Content, firstItem) && presenter.ContentTemplate == template;
                }
            }

            return false;
        }

        // 스팬 셀 하나 — 불투명 표면(아래 행들의 괘선을 덮는다) + 구간 세로 중앙 값.
        // 구간의 모든 행이 선택돼 있으면 선택색으로 칠하고, 아니면 바탕(강조 구간 안이면 옅은 선택색, 밖이면 표면색) 위에 선택된 행과
        // 마우스가 올라간 행(강조 구간 밖일 때만)을 그 행 높이의 띠(선택색 · hover 색)로 내용 아래에 그려 행 하이라이트가 병합 칸을 가로질러 이어진다.
        // 현재 셀이 구간 안에 있으면 셀 공통 문법(AccentSoft 2px 하단 언더라인)을 스팬 셀 전체 폭에 단다.
        // 찾기 검색어가 든 글자는 셀과 같은 찾기 강조를 건다.
        // template 가 있으면(병합 키 + 배지 칸) 글자 대신 그 칸의 셀 템플릿을 구간 첫 행의 항목으로 그린다 — reuse 가 있으면
        // 그 스팬의 내용을 그대로 두고 자리 · 띠 · 언더라인만 고친다.
        private Border BuildSpanCell(
                ModernDataGridColumn definition,
                object value,
                double left,
                double top,
                double width,
                double height,
                double frozenClipLeft,
                int runStart,
                int runEnd,
                bool isCurrent,
                bool isFindCurrent,
                CultureInfo culture,
                double rowHeight,
                int firstStripeRow,
                int lastStripeRow,
                int hoveredIndex,
                Border reuse,
                DataTemplate template,
                object firstItem)
        {
            // 목록 모양 — 병합 칸도 줄과 같은 표시다: 줄이 옅은 선택색으로 칠해지는 조건(고른 줄 · 고른 줄의 묶음에 든 줄) 그대로, 그 줄
            // 높이만큼만 옅은 선택색 띠를 깐다. 여러 줄을 고르면 병합 칸에도 이어지고, 구간이 고른 줄을 넘어 이어져도 고르지 않은 줄 쪽은
            // 칠하지 않는다(2026-12-04, 코덱스 3562e11d 검토). 진한 띠 · hover 띠 · 현재 칸 밑줄은 그리지 않으며 글자색도 바꾸지 않는다.
            bool list = this.IsListLook;
            bool fullySelected = !list && this.IsRunFullySelected(runStart, runEnd);

            // 강조 구간 안의 구간 — 칸 전체를 옅은 선택색으로 칠하고 그 위에 고른 행의 띠만 긋는다(2026-11-26 — 고른 행이 병합 칸에서
            // 끊기지 않는다). 옅게 칠한 줄은 마우스를 올려도 바뀌지 않으므로 hover 띠는 긋지 않는다.
            bool inGroup = !list && !fullySelected && this.highlightStart >= 0
                    && runStart >= this.highlightStart && runEnd <= this.highlightEnd;

            Border cell = reuse ?? new Border();
            cell.Width = Math.Max(0d, width);
            cell.Height = Math.Max(0d, height);

            if (list)
            {
                cell.Background = (Brush)this.resourceSource.FindResource("Brush.Surface");
            }
            else if (inGroup)
            {
                cell.Background = this.GroupHighlightBrush();
            }
            else
            {
                cell.Background = (Brush)this.resourceSource.FindResource(
                        fullySelected ? "Brush.SelectedBackground" : "Brush.Surface");
            }
            cell.ClipToBounds = true;
            cell.IsHitTestVisible = false;
            cell.Clip = null;

            // 스크롤 구간 셀이 고정 구간 밑으로 들어가면 실제 셀처럼 왼쪽을
            // 잘라 낸다 (텍스트 위치는 유지 — 고정 경계에서 실제 컬럼과 동일).
            if (frozenClipLeft > 0d && left < frozenClipLeft)
            {
                RectangleGeometry cellClip = new RectangleGeometry(new Rect(
                        frozenClipLeft - left, 0d,
                        Math.Max(0d, width - (frozenClipLeft - left)), Math.Max(0d, height)));
                cellClip.Freeze();
                cell.Clip = cellClip;
            }

            Grid layout = cell.Child as Grid;
            bool hasContent = false;

            if (layout == null)
            {
                layout = new Grid();
                cell.Child = layout;
            }
            else
            {
                // 다시 쓰는 스팬 — 내용(알약)은 그대로 두고 띠 · 언더라인(사각형)만 걷는다. 내용 표시기의 글자색은 지금 선택에 맞춘다
                // (글자만 보이는 배지가 그 색을 따른다 — 구간 전체가 선택되면 선택 글자색).
                for (int index = layout.Children.Count - 1; index >= 0; index--)
                {
                    if (layout.Children[index] is System.Windows.Shapes.Rectangle)
                    {
                        layout.Children.RemoveAt(index);
                    }
                    else
                    {
                        hasContent = true;
                        ContentPresenter kept = layout.Children[index] as ContentPresenter;

                        if (kept != null)
                        {
                            kept.SetValue(TextElement.ForegroundProperty, this.resourceSource.FindResource(
                                    list ? "Brush.List.Text" : this.SpanTextKey(definition, firstItem, runStart, runEnd, fullySelected)));
                        }
                    }
                }
            }

            int stripeCount = 0;

            // 그린 선택 띠의 자리(스팬 왼쪽 위 기준) — 띠에 걸린 글자를 띠 안쪽만 선택 글자색으로 그릴 때 그 자리로 자른다.
            // 띠를 그리는 이 루프(보이는 행)에서 모아, 긴 구간을 처음부터 끝까지 다시 훑지 않는다.
            GeometryGroup selectedBands = null;

            if (!fullySelected && !list)
            {
                // 화면에 걸친 행만 본다 — 구간이 길어도 보이는 행의 띠만 필요하다.
                for (int rowIndex = firstStripeRow; rowIndex <= lastStripeRow; rowIndex++)
                {
                    bool selected = this.grid.SelectedItems.Count > 0
                            && this.grid.SelectedItems.Contains(this.grid.Items[rowIndex]);

                    if (!selected && (inGroup || rowIndex != hoveredIndex))
                    {
                        continue;
                    }

                    System.Windows.Shapes.Rectangle stripe = new System.Windows.Shapes.Rectangle();
                    stripe.Height = rowHeight;
                    stripe.VerticalAlignment = VerticalAlignment.Top;
                    stripe.Margin = new Thickness(0d, this.RowTop(rowIndex, rowHeight) - this.RowTop(runStart, rowHeight), 0d, 0d);
                    stripe.Fill = (Brush)this.resourceSource.FindResource(
                            selected ? "Brush.SelectedBackground" : "Brush.HoverBackground");

                    // 띠는 내용 아래 층이다.
                    layout.Children.Insert(stripeCount, stripe);
                    stripeCount++;

                    if (selected)
                    {
                        if (selectedBands == null)
                        {
                            selectedBands = new GeometryGroup();
                        }

                        selectedBands.Children.Add(new RectangleGeometry(
                                new Rect(0d, this.RowTop(rowIndex, rowHeight) - this.RowTop(runStart, rowHeight), Math.Max(0d, width), rowHeight)));
                    }
                }
            }

            if (list)
            {
                // 목록 모양 — 화면에 걸친 줄 가운데 줄 바탕이 옅은 선택색인 줄에만 같은 색 띠를 깐다(글자색은 그대로라 글자 겹은 나누지 않는다).
                for (int rowIndex = firstStripeRow; rowIndex <= lastStripeRow; rowIndex++)
                {
                    bool tinted = this.IsHighlighted(rowIndex)
                            || (this.grid.SelectedItems.Count > 0 && this.grid.SelectedItems.Contains(this.grid.Items[rowIndex]));

                    if (!tinted)
                    {
                        continue;
                    }

                    System.Windows.Shapes.Rectangle stripe = new System.Windows.Shapes.Rectangle();
                    stripe.Height = rowHeight;
                    stripe.VerticalAlignment = VerticalAlignment.Top;
                    stripe.Margin = new Thickness(0d, this.RowTop(rowIndex, rowHeight) - this.RowTop(runStart, rowHeight), 0d, 0d);
                    stripe.Fill = (Brush)this.resourceSource.FindResource("Brush.List.Selected");
                    layout.Children.Insert(stripeCount, stripe);
                    stripeCount++;
                }
            }

            if (selectedBands != null)
            {
                selectedBands.Freeze();
            }

            if (!hasContent && template != null)
            {
                ContentPresenter presenter = this.CreateSpanPresenter(
                        template, firstItem, list ? "Brush.List.Text" : this.SpanTextKey(definition, firstItem, runStart, runEnd, fullySelected));

                if (selectedBands == null || !NeedsBandLayer(definition, firstItem))
                {
                    layout.Children.Add(presenter);
                }
                else
                {
                    // 글자만 보이는 배지(완전 투명 색)는 글자 칸과 같다 — 띠 안쪽은 선택 글자색으로 다시 그린다(2026-12-01, 코덱스 e7112214
                    // 검토 ③ — 선택색이 화면 바탕과 반대로 밝거나 진한 테마에서 바탕 기준 글자색이 띠 위에서 읽히지 않았다). 색을 채운 배지는 제 색 그대로다.
                    Grid outsideBadge = new Grid();
                    outsideBadge.Children.Add(presenter);
                    outsideBadge.Clip = Geometry.Combine(
                            new RectangleGeometry(new Rect(0d, 0d, Math.Max(0d, width), Math.Max(0d, height))),
                            selectedBands,
                            GeometryCombineMode.Exclude,
                            null);

                    // 띠 안쪽 겹은 글자만 그린다 — 도는 테두리는 늘 숨겨, 나중에 회전 값이 켜져도(병합을 다시 그리지 않는 객체 목록 등)
                    // 테두리가 둘이 되지 않는다(2026-12-01, 코덱스 7f7006a 검토).
                    ContentPresenter selectedPresenter = this.CreateSpanPresenter(template, firstItem, "Brush.SelectedText");
                    selectedPresenter.Loaded += HideSpinBorders;
                    PaintOnlyLayer insideBadge = new PaintOnlyLayer();
                    insideBadge.Children.Add(selectedPresenter);
                    insideBadge.Clip = selectedBands;

                    layout.Children.Add(outsideBadge);
                    layout.Children.Add(insideBadge);
                }
            }
            else if (!hasContent)
            {
                // 구간 전체가 선택색으로 칠해지면 글자도 선택 글자색이다 — 선택색이 진한 테마에서 기본 글자색은 그 위에서 읽히지 않는다.
                TextBlock text = this.CreateSpanText(
                        definition, value, culture, isFindCurrent,
                        list ? "Brush.List.Text" : fullySelected ? "Brush.SelectedText" : "Brush.TextPrimary");
                Geometry bands = selectedBands;

                if (bands == null)
                {
                    layout.Children.Add(text);
                }
                else
                {
                    // 선택 띠가 걸린 구간 — 글자를 두 겹으로 그려 띠 안쪽은 선택 글자색, 바깥쪽은 기본 글자색으로 보인다(2026-11-26).
                    // 선택색이 밝은 테마에서 기본 글자색이 띠 위에 놓여 읽히지 않았다. 글자가 띠 경계에 걸쳐도 각 쪽이 제 바탕에 맞는다.
                    Grid outside = new Grid();
                    outside.Children.Add(text);
                    outside.Clip = Geometry.Combine(
                            new RectangleGeometry(new Rect(0d, 0d, Math.Max(0d, width), Math.Max(0d, height))),
                            bands,
                            GeometryCombineMode.Exclude,
                            null);

                    // 띠 안쪽 겹은 그리기 전용이다 — 화면 낭독기가 같은 값을 두 번 읽지 않게 자동화 트리에서 뺀다(2026-12-01, 코덱스 c7f6873d 검토).
                    PaintOnlyLayer inside = new PaintOnlyLayer();
                    inside.Children.Add(this.CreateSpanText(definition, value, culture, isFindCurrent, "Brush.SelectedText"));
                    inside.Clip = bands;

                    layout.Children.Add(outside);
                    layout.Children.Add(inside);
                }
            }

            if (isCurrent && !list)
            {
                // 현재 셀 언더라인 — 그리드 셀의 현재 셀 표식과 같은 시각 언어.
                System.Windows.Shapes.Rectangle underline = new System.Windows.Shapes.Rectangle();
                underline.Height = 2d;
                underline.VerticalAlignment = VerticalAlignment.Bottom;
                underline.Fill = this.CurrentCellUnderlineBrush();
                layout.Children.Add(underline);
            }

            Canvas.SetLeft(cell, left);
            Canvas.SetTop(cell, top);
            return cell;
        }

        // 배지 스팬의 내용 — 그 칸의 셀 템플릿을 구간 첫 행의 항목으로 그린다. 글자만 보이는 배지는 이 표시기의 글자색(foregroundKey)을 따른다.
        private ContentPresenter CreateSpanPresenter(DataTemplate template, object firstItem, string foregroundKey)
        {
            ContentPresenter presenter = new ContentPresenter();
            presenter.Content = firstItem;
            presenter.ContentTemplate = template;
            presenter.VerticalAlignment = VerticalAlignment.Center;
            presenter.Margin = (Thickness)this.resourceSource.FindResource("Pad.Field");
            presenter.SetValue(TextElement.ForegroundProperty, this.resourceSource.FindResource(foregroundKey));
            return presenter;
        }

        // 합친 배지의 내용 표시기 글자색(글자만 보이는 배지가 따른다) — 구간 전체가 선택되면 선택 글자색. 테두리가 도는 글자만 보이는 배지는
        // 두 겹으로 그리지 않으므로(테두리가 둘이 된다) 배지 글자가 놓인 줄(구간 세로 가운데의 줄)이 선택돼 있으면 글자 전체를 선택 글자색으로
        // 그린다 — 그 줄의 선택 띠 위에서 읽히게(2026-12-01, 코덱스 7b631ace 검토). 그 밖은 기본 글자색이다.
        private string SpanTextKey(ModernDataGridColumn definition, object firstItem, int runStart, int runEnd, bool fullySelected)
        {
            if (fullySelected)
            {
                return "Brush.SelectedText";
            }

            if (IsTextOnlyBadge(definition, firstItem) && IsSpinningBadge(definition, firstItem))
            {
                int textRow = runStart + ((runEnd - runStart + 1) / 2);

                if (textRow <= runEnd && textRow < this.grid.Items.Count && this.grid.SelectedItems.Count > 0
                        && this.grid.SelectedItems.Contains(this.grid.Items[textRow]))
                {
                    return "Brush.SelectedText";
                }
            }

            return "Brush.TextPrimary";
        }

        // 띠 안쪽을 선택 글자색 겹으로 다시 그릴 배지인지 — 글자만 보이고(IsTextOnlyBadge) 그 행의 테두리가 돌지 않는 배지다.
        private static bool NeedsBandLayer(ModernDataGridColumn definition, object item)
        {
            return IsTextOnlyBadge(definition, item) && !IsSpinningBadge(definition, item);
        }

        // 그 행의 배지 테두리가 도는지 — 셀 템플릿과 같은 판정(BadgeSpinBorderMember 의 참 값, 없으면 BadgeSpinValues 의 값 목록)이다.
        private static bool IsSpinningBadge(ModernDataGridColumn definition, object item)
        {
            if (!string.IsNullOrEmpty(definition.BadgeSpinBorderMember))
            {
                return TruthyToBooleanConverter.IsTruthy(MemberPathReader.Read(item, definition.BadgeSpinBorderMember));
            }

            if (!string.IsNullOrEmpty(definition.BadgeSpinValues))
            {
                object shown = new SpinValuesVisibilityConverter(definition.BadgeSpinValues).Convert(
                        MemberPathReader.Read(item, definition.DataPropertyName), typeof(Visibility), null, CultureInfo.InvariantCulture);
                return shown is Visibility && (Visibility)shown == Visibility.Visible;
            }

            return false;
        }

        // 글자만 보이는 배지인지 — 그 행이 강조 값이 아니고, 색 칸의 값이 완전 투명(#00RRGGBB)이거나 색으로 읽히지 않거나, 유도 색의
        // 판정 값이 비어 배경이 없는 배지다. 강조 값인 행은 늘 채운 배지다(행 값으로 가른다, 2026-12-01).
        private static bool IsTextOnlyBadge(ModernDataGridColumn definition, object item)
        {
            if (definition == null || definition.Kind != GridColumnKind.Badge)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(definition.BadgeAccentValues)
                    && new BadgeAccentColorConverter(definition.BadgeAccentValues, null, false).IsAccent(
                            MemberPathReader.Read(item, definition.DataPropertyName)))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(definition.BadgeColorMember))
            {
                Color color;
                string text = Convert.ToString(MemberPathReader.Read(item, definition.BadgeColorMember), CultureInfo.InvariantCulture);
                return !ChipColorHelper.TryParseColor(text, out color) || color.A == 0;
            }

            string path = !string.IsNullOrEmpty(definition.BadgeSemanticMember)
                    ? definition.BadgeSemanticMember
                    : !string.IsNullOrEmpty(definition.BadgeGroupMember)
                            ? definition.BadgeGroupMember
                            : definition.BadgeAutoColor ? definition.DataPropertyName : null;

            return path == null || Modern.Lab.Theming.Palette.NormalizeValue(
                    Convert.ToString(MemberPathReader.Read(item, path), CultureInfo.InvariantCulture)).Length == 0;
        }

        // 그 아래의 도는 테두리를 모두 숨긴다(로컬 값이라 회전 판정 바인딩보다 앞선다).
        private static void HideSpinBorders(object sender, RoutedEventArgs e)
        {
            Queue<DependencyObject> pending = new Queue<DependencyObject>();
            pending.Enqueue((DependencyObject)sender);

            while (pending.Count > 0)
            {
                DependencyObject node = pending.Dequeue();

                if (node is Modern.Lab.Controls.Wpf.Display.ModernSpinBorderControl)
                {
                    ((UIElement)node).Visibility = Visibility.Collapsed;
                    continue;
                }

                int count = VisualTreeHelper.GetChildrenCount(node);

                for (int index = 0; index < count; index++)
                {
                    pending.Enqueue(VisualTreeHelper.GetChild(node, index));
                }
            }
        }

        // 그리기 전용 겹 — 띠 안쪽만 선택 글자색으로 다시 그린 글자 · 배지다. 자동화 트리(Control · Content 보기)에 나오지 않고 자식도 내놓지 않는다.
        private sealed class PaintOnlyLayer : Grid
        {
            protected override AutomationPeer OnCreateAutomationPeer()
            {
                return new PaintOnlyPeer(this);
            }
        }

        private sealed class PaintOnlyPeer : FrameworkElementAutomationPeer
        {
            internal PaintOnlyPeer(FrameworkElement owner) : base(owner)
            {
            }

            protected override bool IsControlElementCore()
            {
                return false;
            }

            protected override bool IsContentElementCore()
            {
                return false;
            }

            protected override List<AutomationPeer> GetChildrenCore()
            {
                return null;
            }
        }

        // 스팬 글자 — 그 아래 셀과 같은 글자(Format · 셀 문화권) · 글자 크기 · 정렬 · 장평이고, 찾기 검색어가 들었으면 찾기 강조를 건다.
        private TextBlock CreateSpanText(
                ModernDataGridColumn definition,
                object value,
                CultureInfo culture,
                bool isFindCurrent,
                string foregroundKey)
        {
            TextBlock text = new TextBlock();
            text.Text = GridFindController.CellDisplayText(value, definition.Format, culture);
            text.FontSize = (double)this.resourceSource.FindResource("Font.Size.Body");
            text.Foreground = (Brush)this.resourceSource.FindResource(foregroundKey);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.VerticalAlignment = VerticalAlignment.Center;
            text.Margin = (Thickness)this.resourceSource.FindResource("Pad.Field");

            if (this.findKeyword.Length > 0
                    && text.Text.IndexOf(this.findKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                GridFindController.FillHighlightRuns(text, text.Text, this.findKeyword, isFindCurrent, this.resourceSource);
            }

            if (definition.TextAlignment == GridTextAlignment.Center)
            {
                text.TextAlignment = TextAlignment.Center;
            }
            else if (definition.TextAlignment == GridTextAlignment.Right)
            {
                text.TextAlignment = TextAlignment.Right;
            }

            double widthRatio = this.widthRatioGetter();

            if (Math.Abs(widthRatio - 1d) >= 0.001)
            {
                text.LayoutTransform = GridColumnFactory.CreateWidthTransform(widthRatio);
            }

            return text;
        }

        // 현재 셀 표식 브러시 (AccentSoft) — 처음 필요할 때 토큰에서 만든다.
        private Brush currentUnderlineBrush;

        private Brush CurrentCellUnderlineBrush()
        {
            if (this.currentUnderlineBrush == null)
            {
                Color accentSoft = (Color)this.resourceSource.FindResource("Color.AccentSoft");
                SolidColorBrush brush = new SolidColorBrush(accentSoft);
                brush.Freeze();
                this.currentUnderlineBrush = brush;
            }

            return this.currentUnderlineBrush;
        }

        // 구간의 모든 행이 선택돼 있는지 — 스팬 셀의 선택색 되비침용.
        private bool IsRunFullySelected(int runStart, int runEnd)
        {
            if (this.grid.SelectedItems.Count == 0
                    || this.grid.SelectedItems.Count < runEnd - runStart + 1)
            {
                return false;
            }

            for (int index = runStart; index <= runEnd; index++)
            {
                if (!this.grid.SelectedItems.Contains(this.grid.Items[index]))
                {
                    return false;
                }
            }

            return true;
        }

        // 병합 판정용 값 비교 — DataTable의 빈 값(DBNull)과 null을 같게 본다.
        private static bool AreMergeValuesEqual(object left, object right)
        {
            object normalizedLeft = left == DBNull.Value ? null : left;
            object normalizedRight = right == DBNull.Value ? null : right;

            return object.Equals(normalizedLeft, normalizedRight);
        }

        // ===== 동기화 훅 (그룹 헤더/집계 푸터 스트립과 같은 문법) =====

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

            this.headersPresenter = null;
            this.rowsPresenter = null;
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
            this.QueueRefresh();
        }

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
            this.QueueRefresh();
        }

        // 스팬 셀은 세로/가로 스크롤 모두 따라가야 한다 (푸터는 가로만 봤다).
        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // 내용 높이만 바뀐 경우도 다시 그린다 — 줄을 펼치거나 접으면 스크롤 위치와 보이는 영역은 그대로인 채 줄들의 자리가 바뀐다.
            // 목록 모양의 묶음 막대는 줄의 실제 자리에 서므로, 무시하면 접은 뒤에도 펼쳤을 때의 길이로 남았다(2026-12-04, 코덱스 4b54a57e 검토).
            if (Math.Abs(e.VerticalChange) > 0.001
                    || Math.Abs(e.HorizontalChange) > 0.001
                    || Math.Abs(e.ViewportHeightChange) > 0.001
                    || Math.Abs(e.ViewportWidthChange) > 0.001
                    || Math.Abs(e.ExtentHeightChange) > 0.001)
            {
                this.QueueRefresh();
            }
        }
    }
}
