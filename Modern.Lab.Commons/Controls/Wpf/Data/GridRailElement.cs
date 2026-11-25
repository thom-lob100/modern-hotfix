using System;
using System.Collections.Specialized;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 분할 레일 셀의 그림(<see cref="GridColumnKind.Rail"/>, 2026-11-24) — 묶음 키 칸마다 세로 줄 하나, 맨 오른쪽에 행 점 하나.
    /// 그릴 때마다 그리드의 **보이는 순서**에서 바로 앞 · 뒤 행의 키를 읽어 줄을 이을지 정하므로 칸 필터 · 정렬 뒤에도 맞는다.
    /// 줄 i 는 바깥 줄(0)부터 i 까지의 키가 모두 같고 비어 있지 않을 때만 이웃 행과 이어진다. 묶음의 첫 행에 점이 서고,
    /// 가로선은 새로 시작한 줄의 바로 바깥 줄에서 행 점까지 긋는다. 점은 판정 칸에 값이 있으면 채우고 없으면 비운다.
    /// 읽기 전용 그리드 전용이다 — <c>DataRowView</c> 행에만 그리고(객체 목록의 행은 빈 칸), 다시 그리는 때는 다시 묶기 · 칸 필터 · 정렬이다
    /// (행 값이 제자리에서 바뀌는 것은 듣지 않는다). 선과 점은 평소 옅은 회색이고, 행이 제 글자색을 가졌으면(고른 행 · 강조된 행의
    /// 선택 글자색, 행 글자색 지정) 그 색을 따른다 — 선택색 위에서 회색 선은 묻힌다.
    /// </summary>
    internal sealed class GridRailElement : FrameworkElement
    {
        // 줄 간격과 첫 줄의 자리는 머리글 글자에 맞춘 값이다 — 머리글을 한 글자씩 띄어 적으면(`W C L`) 글자가 제 줄 위에 선다
        // (머리글 왼쪽 여백 12 + 글자 반 폭, 글자 + 공백 하나의 간격 12).
        private const double LaneGap = 12d;
        private const double SidePadding = 17d;
        private const double DotRadius = 3d;
        private const double LineThickness = 1d;
        private const double RowSeam = 1d;

        internal static readonly DependencyProperty KeyMembersProperty = DependencyProperty.Register(
                "KeyMembers", typeof(string), typeof(GridRailElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        internal static readonly DependencyProperty DotMembersProperty = DependencyProperty.Register(
                "DotMembers", typeof(string), typeof(GridRailElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

        // 행(셀)의 글자색을 물려받는다 — 그리드가 고른 행 · 강조된 행의 글자색을 선택 글자색으로 바꾸면 이 값이 바뀌고 다시 그린다.
        internal static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
                typeof(GridRailElement),
                new FrameworkPropertyMetadata(
                        SystemColors.ControlTextBrush,
                        FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        private DataGrid owner;
        private ItemCollection watched;

        // 셀 템플릿(FrameworkElementFactory)이 만들므로 생성자는 public 이어야 한다.
        public GridRailElement()
        {
            this.SnapsToDevicePixels = true;
            this.IsHitTestVisible = false;
            this.DataContextChanged += this.OnDataContextChanged;
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
        }

        internal string KeyMembers
        {
            get { return (string)this.GetValue(KeyMembersProperty); }
            set { this.SetValue(KeyMembersProperty, value); }
        }

        internal string DotMembers
        {
            get { return (string)this.GetValue(DotMembersProperty); }
            set { this.SetValue(DotMembersProperty, value); }
        }

        /// <summary>줄 수(키 칸 수 + 행 점)에 맞는 레일 폭.</summary>
        internal static double WidthFor(string keyMembers)
        {
            return (SidePadding * 2d) + (Split(keyMembers).Length * LaneGap);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double height = double.IsInfinity(availableSize.Height) ? 0d : availableSize.Height;
            return new Size(WidthFor(this.KeyMembers), height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            DataRowView current = this.DataContext as DataRowView;

            if (current == null || this.ActualHeight <= 0d)
            {
                return;
            }

            string[] keys = Split(this.KeyMembers);
            string[] dots = Split(this.DotMembers);
            int lanes = keys.Length;
            DataGrid grid = this.Owner();
            int index = this.IndexOf(grid, current);
            DataRowView previous = index > 0 ? grid.Items[index - 1] as DataRowView : null;

            // 새 묶음이 시작하는 가장 바깥 줄 — 그 줄부터 안쪽 줄과 행 점까지 점이 선다. 모든 줄이 앞 행과 같으면 행 점만 새로 선다.
            int firstNew = lanes;

            for (int lane = 0; lane < lanes; lane++)
            {
                if (!SameUpTo(current, previous, keys, lane))
                {
                    firstNew = lane;
                    break;
                }
            }

            Brush rowBrush = this.RowTextBrush();
            Brush lineBrush = rowBrush ?? this.BrushOf("Brush.TextPlaceholder", Brushes.Gray);
            Brush dotBrush = rowBrush ?? this.BrushOf("Brush.TextSecondary", Brushes.DimGray);
            Pen linePen = new Pen(lineBrush, LineThickness);
            Pen dotPen = new Pen(dotBrush, LineThickness);

            if (lineBrush.IsFrozen)
            {
                linePen.Freeze();
            }

            if (dotBrush.IsFrozen)
            {
                dotPen.Freeze();
            }

            double middle = Math.Round(this.ActualHeight / 2d) + 0.5d;
            double top = -RowSeam;
            double bottom = this.ActualHeight + RowSeam;

            for (int lane = 0; lane < lanes; lane++)
            {
                double x = LaneX(lane);
                bool hasDot = lane >= firstNew;
                bool childHere = firstNew == lane + 1;
                bool childBelow = this.ChildBelow(grid, index, current, keys, lane);

                // 위에서 내려오는 선 — 이 행에서 자식이 갈라지거나 아래에 갈라질 자식이 더 있을 때만 이 행을 지난다.
                if (!hasDot && (childHere || childBelow))
                {
                    drawingContext.DrawLine(linePen, new Point(x, top), new Point(x, middle));
                }

                if (childBelow)
                {
                    drawingContext.DrawLine(linePen, new Point(x, hasDot ? middle + DotRadius : middle), new Point(x, bottom));
                }
            }

            // 가로선 — 새로 시작한 줄의 바로 바깥 줄(없으면 첫 줄의 점)에서 행 점까지, 점은 비켜 간다.
            int start = firstNew <= 0 ? 0 : firstNew - 1;
            double fromX = LaneX(start) + (start >= firstNew ? DotRadius : 0d);

            for (int lane = start + 1; lane <= lanes; lane++)
            {
                double toX = LaneX(lane) - DotRadius;

                if (toX > fromX)
                {
                    drawingContext.DrawLine(linePen, new Point(fromX, middle), new Point(toX, middle));
                }

                fromX = LaneX(lane) + DotRadius;
            }

            for (int lane = firstNew; lane <= lanes; lane++)
            {
                bool filled = lane >= dots.Length || dots[lane].Length == 0 || CellOf(current, dots[lane]).Length > 0;
                drawingContext.DrawEllipse(filled ? dotBrush : null, dotPen, new Point(LaneX(lane), middle), DotRadius, DotRadius);
            }
        }

        private static double LaneX(int lane)
        {
            return Math.Round(SidePadding + (lane * LaneGap)) + 0.5d;
        }

        // 두 행이 바깥 줄(0)부터 줄 lane 까지 같은 묶음인지 — 키가 모두 같고 비어 있지 않아야 한다.
        private static bool SameUpTo(DataRowView left, DataRowView right, string[] keys, int lane)
        {
            if (left == null || right == null)
            {
                return false;
            }

            for (int index = 0; index <= lane && index < keys.Length; index++)
            {
                string own = CellOf(left, keys[index]);

                if (own.Length == 0 || !string.Equals(own, CellOf(right, keys[index]), StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static string CellOf(DataRowView view, string column)
        {
            if (view == null || string.IsNullOrEmpty(column))
            {
                return string.Empty;
            }

            DataTable table = view.Row.Table;

            if (!table.Columns.Contains(column))
            {
                return string.Empty;
            }

            // 뷰의 인덱서로 읽는다 — 삭제된 행을 보이는 뷰(RowStateFilter)에서도 그 행의 원래 값을 돌려준다(행에서 바로 읽으면 예외다).
            object value = view[column];
            return value == null || value == DBNull.Value ? string.Empty : value.ToString().Trim();
        }

        private static string[] Split(string members)
        {
            if (string.IsNullOrEmpty(members))
            {
                return new string[0];
            }

            string[] parts = members.Split(',');

            for (int index = 0; index < parts.Length; index++)
            {
                parts[index] = parts[index].Trim();
            }

            return parts;
        }

        // 줄 lane 의 묶음 안에서 이 행 아래에 갈라질 자식(안쪽 줄의 새 묶음, 가장 안쪽 줄이면 다음 행)이 더 있는지.
        private bool ChildBelow(DataGrid grid, int index, DataRowView current, string[] keys, int lane)
        {
            if (grid == null || index < 0)
            {
                return false;
            }

            for (int later = index + 1; later < grid.Items.Count; later++)
            {
                DataRowView row = grid.Items[later] as DataRowView;

                if (!SameUpTo(current, row, keys, lane))
                {
                    return false;
                }

                if (lane == keys.Length - 1 || !SameUpTo(row, grid.Items[later - 1] as DataRowView, keys, lane + 1))
                {
                    return true;
                }
            }

            return false;
        }

        // 보이는 순서(필터 · 정렬이 반영된 그리드 항목)에서 이 행의 자리. 찾지 못하면 -1.
        private int IndexOf(DataGrid grid, DataRowView current)
        {
            if (grid == null)
            {
                return -1;
            }

            DataGridRow row = this.FindAncestor<DataGridRow>();
            int index = row != null ? row.GetIndex() : -1;

            if (index < 0 || index >= grid.Items.Count || !object.ReferenceEquals(grid.Items[index], current))
            {
                index = grid.Items.IndexOf(current);
            }

            return index;
        }

        private DataGrid Owner()
        {
            if (this.owner == null)
            {
                this.owner = this.FindAncestor<DataGrid>();
            }

            return this.owner;
        }

        private T FindAncestor<T>() where T : DependencyObject
        {
            DependencyObject node = VisualTreeHelper.GetParent(this);

            while (node != null)
            {
                T found = node as T;

                if (found != null)
                {
                    return found;
                }

                node = VisualTreeHelper.GetParent(node);
            }

            return null;
        }

        // 행이 제 글자색을 가졌으면 그 색 — 물려받은 글자색이 그리드 기본 글자색과 다를 때다. 기본 그대로면 null(옅은 회색으로 그린다).
        private Brush RowTextBrush()
        {
            SolidColorBrush inherited = this.GetValue(ForegroundProperty) as SolidColorBrush;
            SolidColorBrush primary = this.TryFindResource("Brush.TextPrimary") as SolidColorBrush;

            if (inherited == null || primary == null || inherited.Color == primary.Color)
            {
                return null;
            }

            return inherited;
        }

        private Brush BrushOf(string key, Brush fallback)
        {
            Brush brush = this.TryFindResource(key) as Brush;
            return brush ?? fallback;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            this.InvalidateVisual();
        }

        // 이웃 행이 바뀌는 일(필터 · 정렬 · 다시 묶기)은 이 셀의 데이터가 그대로여도 그림을 바꾼다 — 항목 목록의 변경을 듣는다.
        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            DataGrid grid = this.Owner();

            if (grid == null || object.ReferenceEquals(this.watched, grid.Items))
            {
                this.InvalidateVisual();
                return;
            }

            this.Unwatch();
            this.watched = grid.Items;
            CollectionChangedEventManager.AddHandler(this.watched, this.OnItemsChanged);
            this.InvalidateVisual();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            this.Unwatch();
            this.owner = null;
        }

        private void Unwatch()
        {
            if (this.watched != null)
            {
                CollectionChangedEventManager.RemoveHandler(this.watched, this.OnItemsChanged);
                this.watched = null;
            }
        }

        private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            this.InvalidateVisual();
        }
    }
}
