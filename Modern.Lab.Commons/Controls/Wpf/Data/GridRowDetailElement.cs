using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 줄 펼침 칸(2026-12-02) — 행 세부 템플릿이 만드는 요소다. 펼친 줄이면 그 줄의 <see cref="GridRowDetail"/> 로 머리 한 줄과 계보
    /// (<see cref="GridLineageElement"/>)를 그리고, 접힌 줄이면 비운다(재사용된 행에 낡은 계보가 남지 않는다). 폭은 그리드에 보이는 폭이라
    /// 가로 스크롤과 상관없이 제자리이고, 계보가 그보다 넓으면 계보만 가로로 민다. 안쪽 클릭은 행 선택 · 펼침을 바꾸지 않고, 휠은 바깥 표로 넘긴다.
    /// </summary>
    internal sealed class GridRowDetailElement : Border
    {
        private const double HeaderGap = 6d;

        private GridRowDetailController controller;
        private GridRowDetail shown;

        // 행 세부 템플릿(FrameworkElementFactory)이 만들므로 생성자는 public 이어야 한다.
        public GridRowDetailElement()
        {
            this.Focusable = false;
            this.HorizontalAlignment = HorizontalAlignment.Left;
            this.BorderThickness = new Thickness(0d, 1d, 0d, 0d);
            this.Padding = new Thickness(12d, 8d, 12d, 10d);
            this.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
            this.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderSubtle");
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
            this.DataContextChanged += this.OnDataContextChanged;
            this.IsVisibleChanged += this.OnIsVisibleChanged;
            this.SizeChanged += this.OnSizeChanged;
            this.MouseLeftButtonDown += this.OnMouseDown;
            this.RequestBringIntoView += this.OnRequestBringIntoView;
        }

        internal void ApplyWidth(double width)
        {
            if (double.IsNaN(width) || width <= 0d)
            {
                this.ClearValue(FrameworkElement.WidthProperty);
                return;
            }

            this.Width = Math.Floor(width);
        }

        internal void Refresh()
        {
            GridRowDetailController owner = this.Controller();
            GridRowDetail detail = owner != null && this.IsVisible && owner.IsExpanded(this.DataContext)
                    ? owner.DetailOf(this.DataContext)
                    : null;

            if (owner != null)
            {
                this.ApplyWidth(owner.ViewportWidth);
            }

            if (object.ReferenceEquals(detail, this.shown) && (detail != null || this.Child == null))
            {
                return;
            }

            this.shown = detail;
            this.Child = detail == null ? null : this.Build(detail);
        }

        private UIElement Build(GridRowDetail detail)
        {
            DockPanel panel = new DockPanel();
            panel.LastChildFill = true;

            if (detail.HeaderLeft != null || detail.HeaderRight != null)
            {
                Grid header = new Grid();
                header.Margin = new Thickness(0d, 0d, 0d, HeaderGap);
                DockPanel.SetDock(header, Dock.Top);

                if (detail.HeaderLeft != null)
                {
                    GridCellPartsElement left = new GridCellPartsElement();
                    left.Parts = detail.HeaderLeft;
                    header.Children.Add(left);
                }

                if (detail.HeaderRight != null)
                {
                    GridCellPartsElement right = new GridCellPartsElement();
                    right.Parts = detail.HeaderRight;
                    right.HorizontalAlignment = HorizontalAlignment.Right;
                    header.Children.Add(right);
                }

                panel.Children.Add(header);
            }

            ScrollViewer scroller = new ScrollViewer();
            scroller.Focusable = false;
            scroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroller.Content = new GridLineageElement(detail);
            scroller.PreviewMouseWheel += this.OnInnerMouseWheel;
            panel.Children.Add(scroller);
            return panel;
        }

        private GridRowDetailController Controller()
        {
            if (this.controller == null)
            {
                ModernDataGridControl owner = FindAncestor<ModernDataGridControl>(this);
                this.controller = owner == null ? null : owner.RowDetailController;

                if (this.controller != null)
                {
                    this.controller.Register(this);
                    this.controller.ExpandedChanged += this.OnExpandedChanged;
                }
            }

            return this.controller;
        }

        private static T FindAncestor<T>(DependencyObject start) where T : DependencyObject
        {
            DependencyObject node = VisualTreeHelper.GetParent(start);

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

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            this.shown = null;
            this.Child = null;
            this.Refresh();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (this.controller != null)
            {
                this.controller.Unregister(this);
                this.controller.ExpandedChanged -= this.OnExpandedChanged;
            }

            this.controller = null;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsLoaded)
            {
                this.Refresh();
            }
        }

        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsLoaded)
            {
                this.Refresh();
            }
        }

        private void OnExpandedChanged(object sender, EventArgs e)
        {
            this.Refresh();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (this.controller != null && this.shown != null && this.IsVisible)
            {
                this.controller.ReportExpandedHeight(this.ActualHeight);
            }
        }

        // 펼친 내용 안의 클릭은 행 처리(선택 · 현재 칸 · 펼침)로 넘기지 않는다 — 안쪽 스크롤바는 제 클릭을 먼저 처리한다.
        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        // 안쪽 요소가 보이려고 하면 바깥 표가 가로로 따라가지 않게 막는다.
        private void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
        {
            e.Handled = true;
        }

        // 계보의 가로 스크롤 판은 휠을 먹는다 — 휠은 바깥 표의 세로 스크롤로 넘긴다.
        private void OnInnerMouseWheel(object sender, MouseWheelEventArgs e)
        {
            e.Handled = true;
            UIElement parent = VisualTreeHelper.GetParent(this) as UIElement;

            if (parent == null)
            {
                return;
            }

            MouseWheelEventArgs again = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
            again.RoutedEvent = UIElement.MouseWheelEvent;
            again.Source = this;
            parent.RaiseEvent(again);
        }
    }

    /// <summary>
    /// 줄 펼침 표식(2026-12-02) — 펼침 내용이 있는 줄의 첫 표시 칸 왼쪽에 ▸(접힘) · ▾(펼침)을 그린다. 측정에 참여하지 않고 입력은 셀로 통과시킨다.
    /// 펼침 내용이 있는 그리드는 첫 표시 칸의 왼쪽 안쪽 여백을 표식 자리만큼 늘린다(그 칸의 모든 줄 — 글자 줄이 맞도록).
    /// </summary>
    internal sealed class GridRowDetailGlyph : FrameworkElement
    {
        private const string CollapsedGlyph = "";
        private const string ExpandedGlyph = "";

        private ModernDataGridControl owner;
        private GridRowDetailController controller;
        private DataGridCell cell;
        private string glyph = string.Empty;

        // 셀 템플릿(XAML)이 만들므로 생성자는 public 이어야 한다.
        public GridRowDetailGlyph()
        {
            this.IsHitTestVisible = false;
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
            this.DataContextChanged += this.OnDataContextChanged;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            if (this.glyph.Length == 0)
            {
                return;
            }

            FontFamily family = this.TryFindResource("Font.Family.Icon") as FontFamily;
            object size = this.TryFindResource("Font.Size.IconSm");
            Brush brush = this.TryFindResource("Brush.TextSecondary") as Brush;
            object pad = this.TryFindResource("Pad.Field");

            if (family == null || !(size is double) || brush == null || !(pad is Thickness))
            {
                return;
            }

            FormattedText text = new FormattedText(
                    this.glyph,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                    (double)size,
                    brush,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double top = Math.Max(0d, (this.RenderSize.Height - text.Height) / 2d);
            drawingContext.DrawText(text, new Point(((Thickness)pad).Left, top));
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            DependencyObject node = VisualTreeHelper.GetParent(this);

            while (node != null)
            {
                if (this.cell == null)
                {
                    this.cell = node as DataGridCell;
                }

                this.owner = node as ModernDataGridControl;

                if (this.owner != null)
                {
                    break;
                }

                node = VisualTreeHelper.GetParent(node);
            }

            this.controller = this.owner == null ? null : this.owner.RowDetailController;

            if (this.controller != null)
            {
                this.controller.ExpandedChanged += this.OnExpandedChanged;
            }

            this.Refresh();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (this.controller != null)
            {
                this.controller.ExpandedChanged -= this.OnExpandedChanged;
            }

            this.controller = null;
            this.owner = null;
            this.cell = null;
            this.glyph = string.Empty;
            this.InvalidateVisual();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            this.Refresh();
        }

        private void OnExpandedChanged(object sender, EventArgs e)
        {
            this.Refresh();
        }

        private void Refresh()
        {
            bool first = this.controller != null && this.cell != null && this.controller.IsActive
                    && this.cell.Column != null && this.cell.Column == this.owner.FirstDisplayedColumn();
            string next = string.Empty;

            if (first && this.controller.HasDetail(this.DataContext))
            {
                next = this.controller.IsExpanded(this.DataContext) ? ExpandedGlyph : CollapsedGlyph;
            }

            object pad = this.TryFindResource("Pad.Field");

            if (this.cell != null && pad is Thickness)
            {
                if (first)
                {
                    Thickness field = (Thickness)pad;
                    this.cell.Padding = new Thickness(field.Left + GridRowDetailController.GlyphReserve, field.Top, field.Right, field.Bottom);
                }
                else if (this.cell.ReadLocalValue(Control.PaddingProperty) != DependencyProperty.UnsetValue)
                {
                    this.cell.ClearValue(Control.PaddingProperty);
                }
            }

            if (!string.Equals(next, this.glyph, StringComparison.Ordinal))
            {
                this.glyph = next;
                this.InvalidateVisual();
            }
        }
    }
}
