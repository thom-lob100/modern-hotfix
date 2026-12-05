using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Theming;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 묶음 띠 그림(2026-12-02 처음 · 2026-12-03 표시 전용으로 다시) — 띠를 켠 그리드의 행 템플릿에서 칸 위에 서는 칸 하나다.
    /// 이 줄 위에 설 띠(바깥 단계부터)를 그린다. 가로 스크롤에도 제자리에 있고(행 템플릿의 세로 전용 스크롤), 폭은 그리드에 보이는
    /// 폭이라 오른쪽 내용은 보이는 끝에 붙는다. 띠 위의 마우스 누름은 여기서 끝난다 — 줄의 셀 이동 · 우클릭 · 더블클릭이 되지 않는다.
    /// 왼쪽 버튼으로 한 번 누르면 띠가 선 줄(묶음의 첫 줄)을 고른다(2026-12-05).
    /// 색 · 글꼴 · 높이는 테마 토큰을 동적으로 참조한다 — 테마를 바꾸면 그대로 따른다.
    /// </summary>
    internal sealed class GridRowBandElement : StackPanel
    {
        private const double SidePadding = 8d;
        private const double PartGap = 10d;
        private const double TitleGap = 8d;
        private const double StepWidth = 9d;
        private const double StepHeight = 8d;
        private const double StepGap = 2d;
        private const double TagPaddingX = 7d;
        private const double TagPaddingY = 1d;
        private const double DimmedOpacity = 0.55d;

        private GridRowBandController controller;
        private GridRowBandController.RowInfo shown;

        // 행 템플릿(XAML)이 만들므로 생성자는 public 이어야 한다.
        public GridRowBandElement()
        {
            this.Orientation = Orientation.Vertical;
            this.HorizontalAlignment = HorizontalAlignment.Left;
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
            this.DataContextChanged += this.OnDataContextChanged;
            this.MouseDown += this.OnBandMouseDown;
        }

        internal void Refresh()
        {
            GridRowBandController owner = this.Controller();
            GridRowBandController.RowInfo info = owner == null ? null : owner.InfoOf(this.DataContext);

            this.ApplyWidth(owner == null ? double.NaN : owner.BandWidth);

            if (object.ReferenceEquals(info, this.shown) && (info != null || this.Children.Count == 0))
            {
                return;
            }

            this.shown = info;
            this.Children.Clear();

            if (info == null)
            {
                return;
            }

            foreach (GridRowBand band in info.Bands)
            {
                // 목록 모양의 그리드는 띠를 직접 그린다(GridBandStripElement) — 높이 · 색 · 글자가 목록 토큰이다.
                this.Children.Add(owner != null && owner.ListLook
                        ? new GridBandStripElement(band, owner.HeightOf(band))
                        : this.BuildStrip(band, owner));
            }
        }

        internal void ApplyWidth(double width)
        {
            if (double.IsNaN(width) || width <= 0d)
            {
                this.ClearValue(WidthProperty);
                this.HorizontalAlignment = HorizontalAlignment.Stretch;
                return;
            }

            this.HorizontalAlignment = HorizontalAlignment.Left;
            this.Width = width;
        }

        // 띠 위의 누름(왼쪽 · 오른쪽 · 두 번)은 띠가 받는다 — 아래 줄의 셀 이동 · 우클릭 · 더블클릭으로 가지 않는다. 왼쪽 버튼의 첫 누름은
        // 띠가 선 줄을 고른다(2026-12-05) — 두 번째 누름(더블클릭)과 다른 버튼은 아무것도 하지 않는다.
        private void OnBandMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (this.Children.Count == 0)
            {
                return;
            }

            e.Handled = true;

            if (e.ChangedButton != MouseButton.Left || e.ClickCount != 1)
            {
                return;
            }

            ModernDataGridControl owner = FindAncestor<ModernDataGridControl>(this);
            DataGridRow row = FindAncestor<DataGridRow>(this);

            if (owner != null && row != null)
            {
                owner.SelectRowFromBand(row);
            }
        }

        private FrameworkElement BuildStrip(GridRowBand band, GridRowBandController owner)
        {
            Border strip = new Border();
            bool outer = band.Level == 0;
            strip.SetResourceReference(Border.BackgroundProperty, outer ? "Brush.SurfaceAlt" : "Brush.Surface");
            strip.SetResourceReference(Border.BorderBrushProperty, outer ? "Brush.Border" : "Brush.BorderSubtle");
            strip.Height = owner == null ? double.NaN : owner.HeightOf(band);
            strip.BorderThickness = outer ? new Thickness(0d, 1d, 0d, 0d) : new Thickness(0d, 1d, 0d, 1d);
            strip.Padding = new Thickness(SidePadding, 0d, SidePadding, 0d);

            DockPanel layout = new DockPanel();
            layout.LastChildFill = true;

            StackPanel trailing = new StackPanel();
            trailing.Orientation = Orientation.Horizontal;
            trailing.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(trailing, Dock.Right);

            StackPanel leading = new StackPanel();
            leading.Orientation = Orientation.Horizontal;
            leading.VerticalAlignment = VerticalAlignment.Center;
            leading.ClipToBounds = true;

            StackPanel target = leading;

            foreach (GridRowBand.Part part in band.Parts)
            {
                if (part.Kind == GridRowBand.PartKind.Spacer)
                {
                    target = trailing;
                    continue;
                }

                FrameworkElement element = BuildPart(part, object.ReferenceEquals(target, trailing));

                if (element != null)
                {
                    target.Children.Add(element);
                }
            }

            layout.Children.Add(trailing);
            layout.Children.Add(leading);

            // 흐린 띠는 내용만 흐리게 한다 — 배경 · 위 선은 그대로라 묶음 경계가 남는다.
            if (band.Dimmed)
            {
                layout.Opacity = DimmedOpacity;
            }

            strip.Child = layout;
            return strip;
        }

        private static FrameworkElement BuildPart(GridRowBand.Part part, bool trailing)
        {
            switch (part.Kind)
            {
                case GridRowBand.PartKind.Title:
                    return BuildText(part.Text, "Font.Size.BodyLg", "Font.Weight.Emphasis", "Brush.TextPrimary", trailing ? 0d : TitleGap, trailing);
                case GridRowBand.PartKind.Strong:
                    return BuildText(part.Text, "Font.Size.Body", "Font.Weight.Emphasis", "Brush.TextPrimary", trailing ? 0d : PartGap, trailing);
                case GridRowBand.PartKind.Note:
                    return BuildText(part.Text, "Font.Size.Body", "Font.Weight.Body", "Brush.TextSecondary", trailing ? 0d : PartGap, trailing);
                case GridRowBand.PartKind.Tag:
                    return BuildTag(part.Text, part.Semantic, trailing);
                case GridRowBand.PartKind.Steps:
                    return BuildSteps(part.States);
                case GridRowBand.PartKind.Marks:
                    return BuildMarks(part.Marks);
                default:
                    return part.Semantic == SemanticKind.None
                            ? BuildText(part.Text, "Font.Size.Body", "Font.Weight.Body", "Brush.TextPrimary", trailing ? 0d : PartGap, trailing)
                            : BuildText(part.Text, "Font.Size.Body", "Font.Weight.Emphasis", SemanticTextKey(part.Semantic), trailing ? 0d : PartGap, trailing);
            }
        }

        private static FrameworkElement BuildText(string text, string sizeKey, string weightKey, string brushKey, double gap, bool trailing)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            TextBlock block = new TextBlock();
            block.Text = text;
            block.VerticalAlignment = VerticalAlignment.Center;
            block.TextTrimming = TextTrimming.CharacterEllipsis;
            block.Margin = trailing ? new Thickness(PartGap, 0d, 0d, 0d) : new Thickness(0d, 0d, gap, 0d);
            block.SetResourceReference(TextBlock.FontSizeProperty, sizeKey);
            block.SetResourceReference(TextBlock.FontWeightProperty, weightKey);
            block.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            ScaleWidth(block);
            return block;
        }

        private static FrameworkElement BuildTag(string text, SemanticKind kind, bool trailing)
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
            tag.VerticalAlignment = VerticalAlignment.Center;
            tag.Padding = new Thickness(TagPaddingX, TagPaddingY, TagPaddingX, TagPaddingY);
            tag.Margin = trailing ? new Thickness(TitleGap, 0d, 0d, 0d) : new Thickness(0d, 0d, TitleGap, 0d);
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

        private static FrameworkElement BuildSteps(ModernStepState[] states)
        {
            if (states.Length == 0)
            {
                return null;
            }

            StackPanel bar = new StackPanel();
            bar.Orientation = Orientation.Horizontal;
            bar.VerticalAlignment = VerticalAlignment.Center;
            bar.Margin = new Thickness(0d, 0d, PartGap - StepGap, 0d);

            foreach (ModernStepState state in states)
            {
                Border step = new Border();
                step.Width = StepWidth;
                step.Height = StepHeight;
                step.Margin = new Thickness(0d, 0d, StepGap, 0d);
                step.SetResourceReference(Border.CornerRadiusProperty, "Radius.Sm");
                step.SetResourceReference(
                        Border.BackgroundProperty,
                        state == ModernStepState.Completed ? "Brush.TextSecondary"
                        : state == ModernStepState.Current ? "Brush.Accent"
                        : state == ModernStepState.Failed ? "Brush.ErrorText"
                        : "Brush.Border");
                bar.Children.Add(step);
            }

            return bar;
        }

        // 상태 네모 줄 — 기본 모양에서는 상태 막대와 같은 크기의 짧은 칸을 상태 토큰 색으로 놓는다.
        private static FrameworkElement BuildMarks(GridBandMark[] marks)
        {
            if (marks.Length == 0)
            {
                return null;
            }

            StackPanel bar = new StackPanel();
            bar.Orientation = Orientation.Horizontal;
            bar.VerticalAlignment = VerticalAlignment.Center;
            bar.Margin = new Thickness(0d, 0d, PartGap - StepGap, 0d);

            foreach (GridBandMark mark in marks)
            {
                Border step = new Border();
                step.Width = StepWidth;
                step.Height = StepHeight;
                step.Margin = new Thickness(0d, 0d, StepGap, 0d);
                step.SetResourceReference(Border.CornerRadiusProperty, "Radius.Sm");
                step.SetResourceReference(
                        Border.BackgroundProperty,
                        mark == GridBandMark.Scrapped ? "Brush.Tone.SquareScrap"
                        : mark == GridBandMark.Done ? "Brush.Tone.SquareDone"
                        : mark == GridBandMark.Failed ? "Brush.Tone.SquareFail"
                        : mark == GridBandMark.Running ? "Brush.Tone.SquareRun"
                        : mark == GridBandMark.Waiting ? "Brush.Tone.SquareWait"
                        : mark == GridBandMark.Over ? "Brush.Tone.SquareOver"
                        : mark == GridBandMark.NoResult ? "Brush.Tone.SquareNone"
                        : "Brush.Border");
                bar.Children.Add(step);
            }

            return bar;
        }

        private static string SemanticTextKey(SemanticKind kind)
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
                default:
                    return "Brush.TextPrimary";
            }
        }

        // 글자 요소의 장평 — 그리드가 물려준 가로 변환을 따른다(머리글 · 셀 글자와 같은 장평).
        private static void ScaleWidth(FrameworkElement element)
        {
            Binding binding = new Binding();
            binding.Path = new PropertyPath(FontWidthScaling.TextWidthTransformProperty);
            binding.RelativeSource = RelativeSource.Self;
            element.SetBinding(FrameworkElement.LayoutTransformProperty, binding);
        }

        private GridRowBandController Controller()
        {
            if (this.controller == null)
            {
                ModernDataGridControl owner = FindAncestor<ModernDataGridControl>(this);
                this.controller = owner == null ? null : owner.RowBandController;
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
            GridRowBandController owner = this.Controller();

            if (owner != null)
            {
                owner.Register(this);
            }

            this.shown = null;
            this.Refresh();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (this.controller != null)
            {
                this.controller.Unregister(this);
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
    }
}
