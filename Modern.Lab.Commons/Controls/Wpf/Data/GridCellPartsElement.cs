using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Theming;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// <see cref="GridCellParts"/> 를 그리는 요소(2026-12-02) — 조각 칸의 셀과 줄 펼침 계보(머리 · 열 머리 · 묶음 이름 · 카드)가 같이 쓴다.
    /// 줄마다 가로로 조각을 놓고 줄은 위에서 아래로 쌓는다. 색 · 글자 크기는 토큰을 리소스 참조로 걸고, 글자는 그리드의 장평을 따른다.
    /// 자동 폭 측정(<see cref="MeasureWidth"/>)은 같은 상수로 잰다 — 배치를 바꾸면 둘을 함께 고친다.
    /// </summary>
    internal sealed class GridCellPartsElement : StackPanel
    {
        internal const double PartGap = 6d;
        internal const double LineGap = 2d;
        internal const double TagPaddingX = 7d;
        internal const double TagPaddingY = 1d;
        internal const double DotSize = 8d;
        internal const double BarWidth = 48d;
        internal const double BarHeight = 4d;
        internal const string CompletedGlyph = "";
        internal const string FailedGlyph = "";

        /// <summary>그릴 값 — <see cref="GridCellParts"/> 면 조각으로, 그 밖의 값은 글자 하나로 그린다.</summary>
        public static readonly DependencyProperty PartsProperty =
            DependencyProperty.Register(
                "Parts",
                typeof(object),
                typeof(GridCellPartsElement),
                new PropertyMetadata(null, OnPartsChanged));

        // 셀 템플릿(FrameworkElementFactory)이 만들므로 생성자는 public 이어야 한다.
        public GridCellPartsElement()
        {
            this.Orientation = Orientation.Vertical;
            this.VerticalAlignment = VerticalAlignment.Center;
            this.HorizontalAlignment = HorizontalAlignment.Left;
        }

        public object Parts
        {
            get { return this.GetValue(PartsProperty); }
            set { this.SetValue(PartsProperty, value); }
        }

        /// <summary>
        /// 값 하나의 그린 폭 — 가장 긴 줄의 폭이다. 글자는 장평(<paramref name="widthRatio"/>)을 곱한다.
        /// </summary>
        internal static double MeasureWidth(object value, Control owner, double widthRatio, double pixelsPerDip)
        {
            GridCellParts parts = value as GridCellParts;

            if (parts == null)
            {
                string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();
                return MeasureText(text, owner, false, "Font.Size.Body", pixelsPerDip) * widthRatio;
            }

            double widest = 0d;

            foreach (IList<GridCellParts.Part> line in parts.Lines())
            {
                double width = 0d;
                int placed = 0;

                foreach (GridCellParts.Part part in line)
                {
                    double partWidth = MeasurePart(part, owner, widthRatio, pixelsPerDip);

                    if (partWidth <= 0d)
                    {
                        continue;
                    }

                    width += partWidth + (placed > 0 ? PartGap : 0d);
                    placed++;
                }

                widest = Math.Max(widest, width);
            }

            return widest;
        }

        private static double MeasurePart(GridCellParts.Part part, Control owner, double widthRatio, double pixelsPerDip)
        {
            switch (part.Kind)
            {
                case GridCellParts.PartKind.Tag:
                    return part.Text.Length == 0 ? 0d
                            : (MeasureText(part.Text, owner, false, "Font.Size.Helper", pixelsPerDip) * widthRatio) + (TagPaddingX * 2d);
                case GridCellParts.PartKind.Mark:
                    if (part.State == ModernStepState.Completed || part.State == ModernStepState.Failed)
                    {
                        Typeface icon = new Typeface(
                                (FontFamily)owner.FindResource("Font.Family.Icon"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
                        return GridAutoFitMeasurer.MeasureText(
                                part.State == ModernStepState.Completed ? CompletedGlyph : FailedGlyph,
                                icon,
                                (double)owner.FindResource("Font.Size.IconSm"),
                                pixelsPerDip);
                    }

                    return DotSize;
                case GridCellParts.PartKind.Bar:
                    return BarWidth;
                case GridCellParts.PartKind.Strong:
                    return MeasureText(part.Text, owner, true, "Font.Size.Body", pixelsPerDip) * widthRatio;
                default:
                    return MeasureText(part.Text, owner, false, "Font.Size.Body", pixelsPerDip) * widthRatio;
            }
        }

        private static double MeasureText(string text, Control owner, bool strong, string sizeKey, double pixelsPerDip)
        {
            Typeface typeface = new Typeface(
                    owner.FontFamily,
                    FontStyles.Normal,
                    strong ? (FontWeight)owner.FindResource("Font.Weight.Emphasis") : (FontWeight)owner.FindResource("Font.Weight.Body"),
                    FontStretches.Normal);
            return GridAutoFitMeasurer.MeasureText(text, typeface, (double)owner.FindResource(sizeKey), pixelsPerDip);
        }

        private static void OnPartsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GridCellPartsElement)d).Rebuild();
        }

        private void Rebuild()
        {
            this.Children.Clear();
            object value = this.Parts;
            GridCellParts parts = value as GridCellParts;

            if (parts == null)
            {
                string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();

                if (text.Length > 0)
                {
                    this.Children.Add(BuildText(text, false, "Brush.TextPrimary"));
                }

                return;
            }

            IList<IList<GridCellParts.Part>> lines = parts.Lines();

            for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                StackPanel row = new StackPanel();
                row.Orientation = Orientation.Horizontal;
                row.Margin = new Thickness(0d, lineIndex == 0 ? 0d : LineGap, 0d, 0d);

                foreach (GridCellParts.Part part in lines[lineIndex])
                {
                    FrameworkElement element = BuildPart(part);

                    if (element == null)
                    {
                        continue;
                    }

                    element.VerticalAlignment = VerticalAlignment.Center;

                    if (row.Children.Count > 0)
                    {
                        element.Margin = new Thickness(PartGap, element.Margin.Top, 0d, element.Margin.Bottom);
                    }

                    row.Children.Add(element);
                }

                if (row.Children.Count > 0 || lines.Count == 1)
                {
                    this.Children.Add(row);
                }
            }
        }

        private static FrameworkElement BuildPart(GridCellParts.Part part)
        {
            switch (part.Kind)
            {
                case GridCellParts.PartKind.Tag:
                    return BuildTag(part.Text, part.Semantic);
                case GridCellParts.PartKind.Mark:
                    return BuildMark(part.State);
                case GridCellParts.PartKind.Strong:
                    return part.Text.Length == 0 ? null : BuildText(part.Text, true, "Brush.TextPrimary");
                case GridCellParts.PartKind.Note:
                    return part.Text.Length == 0 ? null : BuildText(part.Text, false, "Brush.TextSecondary");
                case GridCellParts.PartKind.Bar:
                    return BuildBar(part.Ratio);
                default:
                    return part.Text.Length == 0 ? null : BuildText(part.Text, false, TextBrushOf(part.Semantic));
            }
        }

        private static string TextBrushOf(SemanticKind kind)
        {
            switch (kind)
            {
                case SemanticKind.Error:
                    return "Brush.ErrorText";
                case SemanticKind.Warning:
                    return "Brush.WarningText";
                case SemanticKind.Success:
                    return "Brush.SuccessText";
                case SemanticKind.Info:
                    return "Brush.InfoText";
                case SemanticKind.Neutral:
                    return "Brush.NeutralText";
                default:
                    return "Brush.TextPrimary";
            }
        }

        private static FrameworkElement BuildText(string text, bool strong, string brushKey)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.SetResourceReference(TextBlock.FontSizeProperty, "Font.Size.Body");
            block.SetResourceReference(TextBlock.FontWeightProperty, strong ? "Font.Weight.Emphasis" : "Font.Weight.Body");
            block.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            ScaleWidth(block);
            return block;
        }

        private static FrameworkElement BuildTag(string text, SemanticKind kind)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            string background;
            string foreground;

            switch (kind)
            {
                case SemanticKind.Error:
                    background = "Brush.ErrorBackground";
                    foreground = "Brush.ErrorText";
                    break;
                case SemanticKind.Warning:
                    background = "Brush.WarningBackground";
                    foreground = "Brush.WarningText";
                    break;
                case SemanticKind.Success:
                    background = "Brush.SuccessBackground";
                    foreground = "Brush.SuccessText";
                    break;
                case SemanticKind.Info:
                    background = "Brush.InfoBackground";
                    foreground = "Brush.InfoText";
                    break;
                default:
                    background = "Brush.NeutralBackground";
                    foreground = "Brush.NeutralText";
                    break;
            }

            Border tag = new Border();
            tag.Padding = new Thickness(TagPaddingX, TagPaddingY, TagPaddingX, TagPaddingY);
            tag.SetResourceReference(Border.CornerRadiusProperty, "Radius.Pill");
            tag.SetResourceReference(Border.BackgroundProperty, background);

            TextBlock label = new TextBlock();
            label.Text = text;
            label.SetResourceReference(TextBlock.FontSizeProperty, "Font.Size.Helper");
            label.SetResourceReference(TextBlock.ForegroundProperty, foreground);
            ScaleWidth(label);
            tag.Child = label;
            return tag;
        }

        private static FrameworkElement BuildMark(ModernStepState state)
        {
            if (state == ModernStepState.Completed || state == ModernStepState.Failed)
            {
                TextBlock glyph = new TextBlock();
                glyph.Text = state == ModernStepState.Completed ? CompletedGlyph : FailedGlyph;
                glyph.SetResourceReference(TextBlock.FontFamilyProperty, "Font.Family.Icon");
                glyph.SetResourceReference(TextBlock.FontSizeProperty, "Font.Size.IconSm");
                glyph.SetResourceReference(
                        TextBlock.ForegroundProperty,
                        state == ModernStepState.Completed ? "Brush.SuccessText" : "Brush.ErrorText");
                return glyph;
            }

            Ellipse dot = new Ellipse();
            dot.Width = DotSize;
            dot.Height = DotSize;

            if (state == ModernStepState.Current)
            {
                dot.SetResourceReference(Shape.FillProperty, "Brush.Accent");
            }
            else
            {
                dot.StrokeThickness = 1d;
                dot.SetResourceReference(Shape.StrokeProperty, "Brush.BorderHover");
            }

            return dot;
        }

        private static FrameworkElement BuildBar(double ratio)
        {
            Grid track = new Grid();
            track.Width = BarWidth;
            track.Height = BarHeight;

            Border back = new Border();
            back.SetResourceReference(Border.BackgroundProperty, "Brush.BorderSubtle");
            back.SetResourceReference(Border.CornerRadiusProperty, "Radius.Sm");
            track.Children.Add(back);

            Border fill = new Border();
            fill.HorizontalAlignment = HorizontalAlignment.Left;
            fill.Width = Math.Round(BarWidth * ratio);
            fill.SetResourceReference(Border.BackgroundProperty, "Brush.TextSecondary");
            fill.SetResourceReference(Border.CornerRadiusProperty, "Radius.Sm");
            track.Children.Add(fill);
            return track;
        }

        // 글자 요소의 장평 — 그리드가 물려준 가로 변환을 따른다(머리글 · 셀 글자와 같은 장평).
        private static void ScaleWidth(FrameworkElement element)
        {
            Binding binding = new Binding();
            binding.Path = new PropertyPath(FontWidthScaling.TextWidthTransformProperty);
            binding.RelativeSource = RelativeSource.Self;
            element.SetBinding(FrameworkElement.LayoutTransformProperty, binding);
        }
    }
}
