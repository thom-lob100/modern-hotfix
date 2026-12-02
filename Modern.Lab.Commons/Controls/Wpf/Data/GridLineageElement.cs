using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Modern.Lab.Controls.Wpf.Display;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 줄 펼침 계보 그림(2026-12-02) — <see cref="GridRowDetail"/> 의 열 머리 · 묶음 · 카드를 가지 트리로 놓고 부모와 자식 카드를 선으로 잇는다.
    /// 배치: 열 0 은 묶음 이름, 카드는 열 1 부터다. 열 폭은 그 열에서 가장 넓은 것(열 머리 · 카드)이라 글자가 잘리지 않는다. 카드는 한 줄
    /// 자리를 차지하고, 자식이 있는 카드는 첫 자식과 같은 줄에 선다(나머지 자식은 아래 줄로). 묶음은 아래로 쌓고 묶음 사이에 옅은 가로줄을 긋는다.
    /// 선은 카드 아래에 깔리도록 이 판의 <c>OnRender</c> 에서 그리고, 색은 늘 같은 중립 토큰이다 — 대기 카드로 들어가는 마지막 가로 토막만 점선이다.
    /// </summary>
    internal sealed class GridLineageElement : Panel
    {
        private const double ColumnGap = 28d;
        private const double RowGap = 6d;
        private const double HeaderGap = 6d;
        private const double GroupGap = 14d;
        private const double CardPaddingX = 8d;
        private const double CardPaddingY = 4d;
        private const double CardMinWidth = 96d;

        private readonly GridRowDetail detail;
        private readonly List<FrameworkElement> headers = new List<FrameworkElement>();
        private readonly List<FrameworkElement> labels = new List<FrameworkElement>();
        private readonly Dictionary<GridRowDetail.DetailCard, FrameworkElement> cards = new Dictionary<GridRowDetail.DetailCard, FrameworkElement>();
        private readonly Dictionary<GridRowDetail.DetailCard, int> rows = new Dictionary<GridRowDetail.DetailCard, int>();
        private readonly Dictionary<GridRowDetail.DetailCard, Rect> placed = new Dictionary<GridRowDetail.DetailCard, Rect>();
        private readonly List<int> groupStarts = new List<int>();
        private readonly List<int> groupRows = new List<int>();
        private double[] columnWidths = new double[0];
        private double headerHeight;
        private double rowHeight;

        internal GridLineageElement(GridRowDetail detail)
        {
            this.detail = detail;
            this.SnapsToDevicePixels = true;
            this.Build();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            Size infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
            int columnCount = Math.Max(this.detail.Columns.Count, 1);

            foreach (GridRowDetail.DetailGroup group in this.detail.Groups)
            {
                foreach (GridRowDetail.DetailCard card in group.Cards)
                {
                    columnCount = Math.Max(columnCount, card.Column + 1);
                }
            }

            this.columnWidths = new double[columnCount];
            this.headerHeight = 0d;
            this.rowHeight = 0d;

            for (int index = 0; index < this.headers.Count; index++)
            {
                this.headers[index].Measure(infinite);
                this.columnWidths[index] = Math.Max(this.columnWidths[index], this.headers[index].DesiredSize.Width);
                this.headerHeight = Math.Max(this.headerHeight, this.headers[index].DesiredSize.Height);
            }

            foreach (FrameworkElement label in this.labels)
            {
                label.Measure(infinite);
                this.columnWidths[0] = Math.Max(this.columnWidths[0], label.DesiredSize.Width);
            }

            foreach (KeyValuePair<GridRowDetail.DetailCard, FrameworkElement> pair in this.cards)
            {
                pair.Value.Measure(infinite);
                int column = pair.Key.Column;
                this.columnWidths[column] = Math.Max(this.columnWidths[column], Math.Max(CardMinWidth, pair.Value.DesiredSize.Width));
                this.rowHeight = Math.Max(this.rowHeight, pair.Value.DesiredSize.Height);
            }

            double width = 0d;

            for (int index = 0; index < columnCount; index++)
            {
                width += this.columnWidths[index] + (index > 0 ? ColumnGap : 0d);
            }

            double height = this.HeaderBlock();

            for (int groupIndex = 0; groupIndex < this.groupRows.Count; groupIndex++)
            {
                height += this.GroupHeight(groupIndex) + (groupIndex > 0 ? GroupGap : 0d);
            }

            return new Size(Math.Ceiling(width), Math.Ceiling(height));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            this.placed.Clear();

            for (int index = 0; index < this.headers.Count; index++)
            {
                this.headers[index].Arrange(new Rect(this.LeftOf(index), 0d, this.columnWidths[index], this.headerHeight));
            }

            double groupTop = this.HeaderBlock();

            for (int groupIndex = 0; groupIndex < this.detail.Groups.Count; groupIndex++)
            {
                GridRowDetail.DetailGroup group = this.detail.Groups[groupIndex];
                int start = this.groupStarts[groupIndex];
                FrameworkElement label = this.labels[groupIndex];
                label.Arrange(new Rect(0d, groupTop, this.columnWidths[0], Math.Max(label.DesiredSize.Height, this.rowHeight)));

                foreach (GridRowDetail.DetailCard card in group.Cards)
                {
                    int localRow = this.rows[card] - start;
                    Rect rect = new Rect(
                            this.LeftOf(card.Column),
                            groupTop + (localRow * (this.rowHeight + RowGap)),
                            this.columnWidths[card.Column],
                            this.rowHeight);
                    this.cards[card].Arrange(rect);
                    this.placed[card] = rect;
                }

                groupTop += this.GroupHeight(groupIndex) + GroupGap;
            }

            this.InvalidateVisual();
            return finalSize;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            Brush lineBrush = this.TryFindResource("Brush.BorderHover") as Brush;
            Brush separatorBrush = this.TryFindResource("Brush.BorderSubtle") as Brush;

            if (lineBrush == null || separatorBrush == null)
            {
                return;
            }

            Pen solid = new Pen(lineBrush, 1d);
            Pen dashed = new Pen(lineBrush, 1d);
            dashed.DashStyle = new DashStyle(new double[] { 2d, 2d }, 0d);
            Pen separator = new Pen(separatorBrush, 1d);
            solid.Freeze();
            dashed.Freeze();
            separator.Freeze();

            double groupTop = this.HeaderBlock();

            for (int groupIndex = 0; groupIndex < this.groupRows.Count - 1; groupIndex++)
            {
                groupTop += this.GroupHeight(groupIndex);
                double y = Snap(groupTop + (GroupGap / 2d));
                DrawSnapped(drawingContext, separator, new Point(0d, y), new Point(this.RenderSize.Width, y));
                groupTop += GroupGap;
            }

            foreach (KeyValuePair<GridRowDetail.DetailCard, Rect> pair in this.placed)
            {
                GridRowDetail.DetailCard child = pair.Key;
                Rect parentRect;

                if (child.Parent == null || !this.placed.TryGetValue(child.Parent, out parentRect))
                {
                    continue;
                }

                Rect childRect = pair.Value;
                double startX = parentRect.Right;
                double startY = Snap(parentRect.Top + (parentRect.Height / 2d));
                double endX = childRect.Left;
                double endY = Snap(childRect.Top + (childRect.Height / 2d));
                Pen last = child.Frame == ModernStepState.Pending ? dashed : solid;

                if (Math.Abs(endY - startY) < 0.5d)
                {
                    DrawSnapped(drawingContext, last, new Point(startX, startY), new Point(endX, endY));
                    continue;
                }

                double middleX = Snap(startX + ((endX - startX) / 2d));
                DrawSnapped(drawingContext, solid, new Point(startX, startY), new Point(middleX, startY));
                DrawSnapped(drawingContext, solid, new Point(middleX, startY), new Point(middleX, endY));
                DrawSnapped(drawingContext, last, new Point(middleX, endY), new Point(endX, endY));
            }
        }

        private static double Snap(double value)
        {
            return Math.Floor(value) + 0.5d;
        }

        private static void DrawSnapped(DrawingContext drawingContext, Pen pen, Point from, Point to)
        {
            GuidelineSet guidelines = new GuidelineSet();
            guidelines.GuidelinesX.Add(from.X);
            guidelines.GuidelinesX.Add(to.X);
            guidelines.GuidelinesY.Add(from.Y);
            guidelines.GuidelinesY.Add(to.Y);
            drawingContext.PushGuidelineSet(guidelines);
            drawingContext.DrawLine(pen, from, to);
            drawingContext.Pop();
        }

        private double HeaderBlock()
        {
            return this.headers.Count == 0 ? 0d : this.headerHeight + HeaderGap;
        }

        private double GroupHeight(int groupIndex)
        {
            int count = this.groupRows[groupIndex];
            double cardsHeight = (count * this.rowHeight) + (Math.Max(0, count - 1) * RowGap);
            return Math.Max(cardsHeight, this.labels[groupIndex].DesiredSize.Height);
        }

        private double LeftOf(int column)
        {
            double left = 0d;

            for (int index = 0; index < column && index < this.columnWidths.Length; index++)
            {
                left += this.columnWidths[index] + ColumnGap;
            }

            return left;
        }

        private void Build()
        {
            foreach (GridCellParts header in this.detail.Columns)
            {
                GridCellPartsElement element = new GridCellPartsElement();
                element.Parts = header;
                element.VerticalAlignment = VerticalAlignment.Bottom;
                this.AddChild(element, this.headers);
            }

            int nextRow = 0;

            foreach (GridRowDetail.DetailGroup group in this.detail.Groups)
            {
                GridCellPartsElement label = new GridCellPartsElement();
                label.Parts = group.Label;
                label.VerticalAlignment = VerticalAlignment.Top;
                this.AddChild(label, this.labels);

                int start = nextRow;
                int row = start;

                foreach (GridRowDetail.DetailCard card in group.Cards)
                {
                    this.AddCard(card);

                    if (card.Parent == null)
                    {
                        row = this.Place(card, row);
                    }
                }

                this.groupStarts.Add(start);
                this.groupRows.Add(Math.Max(1, row - start));
                nextRow = start + Math.Max(1, row - start);
            }
        }

        // 카드를 그 줄에 놓고 자식을 같은 줄부터 차례로 놓는다 — 다음에 비는 줄을 돌려준다.
        private int Place(GridRowDetail.DetailCard card, int row)
        {
            this.rows[card] = row;

            if (card.Children.Count == 0)
            {
                return row + 1;
            }

            int next = row;

            foreach (GridRowDetail.DetailCard child in card.Children)
            {
                next = this.Place(child, next);
            }

            return next;
        }

        private void AddCard(GridRowDetail.DetailCard card)
        {
            Grid frame = new Grid();

            if (card.Frame == ModernStepState.Pending)
            {
                Rectangle outline = new Rectangle();
                outline.StrokeThickness = 1d;
                outline.StrokeDashArray = new DoubleCollection(new double[] { 3d, 2d });
                outline.SetResourceReference(Shape.StrokeProperty, "Brush.BorderHover");
                outline.Loaded += OnDashedOutlineLoaded;
                frame.Children.Add(outline);
            }
            else
            {
                Border outline = new Border();
                outline.BorderThickness = new Thickness(1d);
                outline.SetResourceReference(Border.CornerRadiusProperty, "Radius.Sm");
                outline.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
                outline.SetResourceReference(
                        Border.BorderBrushProperty,
                        card.Frame == ModernStepState.Failed ? "Brush.ErrorBorder" : "Brush.Border");
                frame.Children.Add(outline);
            }

            GridCellPartsElement content = new GridCellPartsElement();
            content.Parts = card.Content;
            content.Margin = new Thickness(CardPaddingX, CardPaddingY, CardPaddingX, CardPaddingY);
            content.VerticalAlignment = VerticalAlignment.Center;
            frame.Children.Add(content);

            this.cards[card] = frame;
            this.Children.Add(frame);
        }

        // 점선 테두리는 모서리 반경을 토큰(Radius.Sm)에서 읽는다 — 사각형은 반경을 숫자로만 받는다.
        private static void OnDashedOutlineLoaded(object sender, RoutedEventArgs e)
        {
            Rectangle outline = (Rectangle)sender;
            object radius = outline.TryFindResource("Radius.Sm");

            if (radius is CornerRadius)
            {
                outline.RadiusX = ((CornerRadius)radius).TopLeft;
                outline.RadiusY = ((CornerRadius)radius).TopLeft;
            }
        }

        private void AddChild(FrameworkElement element, List<FrameworkElement> list)
        {
            list.Add(element);
            this.Children.Add(element);
        }
    }
}
