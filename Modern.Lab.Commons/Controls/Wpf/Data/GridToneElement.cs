using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 상태 칸(<see cref="GridColumnKind.Tone"/>)의 그림(2026-12-04) — 값의 글자를 줄의 상태 이름(<see cref="GridTones"/>)에 맞춰 보통 글자 ·
    /// 굵은 글자 · 옅은 글자 · 알약 · 분류 배지로 그리고, 뒤 표시 글자(<see cref="TagText"/>)가 있으면 글자 뒤에 작은 표시를 붙인다.
    /// 요소 트리를 만들지 않고 직접 그린다 — 줄이 많은 목록에서 가볍고, 알약 · 배지 · 글자의 자리가 줄 높이 안에서 정수 픽셀로 정해진다
    /// (<see cref="GridInk"/>). 색 · 글자 크기는 토큰에서 읽는다.
    /// </summary>
    internal sealed class GridToneElement : FrameworkElement
    {
        // 알약 — 글자 줄 위아래로 2, 좌우 여백 10, 양 끝이 반원이다.
        private const double PillPaddingY = 2d;
        private const double PillPaddingX = 10d;

        // 분류 배지 — 글자 줄 위아래로 1, 좌우 여백 7, 모서리 반지름 4.
        private const double TagPaddingY = 1d;
        private const double TagPaddingX = 7d;
        private const double TagRadius = 4d;

        // 글자 뒤 작은 표시 — 글자와 5 띄우고, 좌우 여백 5, 모서리 반지름 3. 높이는 제 글자 줄이다.
        private const double MiniGap = 5d;
        private const double MiniPaddingX = 5d;
        private const double MiniRadius = 3d;

        // 받은 폭을 정수로 내릴 때의 여유 — 부동소수 오차로 정수 폭이 한 픽셀 내려가지 않게 한다.
        private const double WidthSlack = 0.01d;

        private const string PlainSize = "Font.Size.List";
        private const string PillSize = "Font.Size.ListPill";
        private const string TagSize = "Font.Size.ListTag";
        private const string MiniSize = "Font.Size.ListMini";

        /// <summary>그릴 글자.</summary>
        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(
                "Text",
                typeof(string),
                typeof(GridToneElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>상태 이름 — <see cref="GridTones"/>.</summary>
        public static readonly DependencyProperty ToneProperty =
            DependencyProperty.Register(
                "Tone",
                typeof(string),
                typeof(GridToneElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>글자 뒤 작은 표시의 글자 — 비면 그리지 않는다.</summary>
        public static readonly DependencyProperty TagTextProperty =
            DependencyProperty.Register(
                "TagText",
                typeof(string),
                typeof(GridToneElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        // 찾기 강조 — 검색어(없으면 빈 값)와 이 칸이 지금 일치인지. 찾기 담당(GridFindController)이 넣고 걷는다.
        private string findKeyword = string.Empty;
        private bool findCurrent;

        // 셀 템플릿(FrameworkElementFactory)이 만들므로 생성자는 public 이어야 한다.
        public GridToneElement()
        {
            this.ClipToBounds = true;
            this.SnapsToDevicePixels = true;
        }

        public string Text
        {
            get { return (string)this.GetValue(TextProperty); }
            set { this.SetValue(TextProperty, value); }
        }

        public string Tone
        {
            get { return (string)this.GetValue(ToneProperty); }
            set { this.SetValue(ToneProperty, value); }
        }

        public string TagText
        {
            get { return (string)this.GetValue(TagTextProperty); }
            set { this.SetValue(TagTextProperty, value); }
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new GridInkPeer(this, this.SpokenText);
        }

        // 화면 낭독기가 읽을 글자 — 값의 글자와 뒤 표시의 글자.
        private string SpokenText()
        {
            string value = this.Text ?? string.Empty;
            string tag = this.TagText ?? string.Empty;
            return tag.Length == 0 ? value : value.Length == 0 ? tag : value + " " + tag;
        }

        /// <summary>찾기 강조를 건다 — 글자에서 검색어와 일치하는 구간을 일치색(지금 일치는 진한 색)으로 칠한다. 빈 검색어면 걷는다.</summary>
        internal void SetFind(string keyword, bool isCurrent)
        {
            string next = keyword ?? string.Empty;

            if (string.Equals(next, this.findKeyword, StringComparison.Ordinal) && isCurrent == this.findCurrent)
            {
                return;
            }

            this.findKeyword = next;
            this.findCurrent = isCurrent;
            this.InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            string value = this.Text ?? string.Empty;
            Shape shape = ShapeOf(this.Tone);
            double width = 0d;
            double height = 0d;

            if (value.Length > 0)
            {
                width = GridInk.Text(this, value, SizeKey(shape), shape != Shape.Plain ? GridInk.Strong : GridInk.Body, null).WidthIncludingTrailingWhitespace;
                height = GridInk.Line(this, SizeKey(shape));

                if (shape == Shape.Pill)
                {
                    width += 2d * PillPaddingX;
                    height += 2d * PillPaddingY;
                }
                else if (shape == Shape.Tag)
                {
                    width += 2d * TagPaddingX;
                    height += 2d * TagPaddingY;
                }

                width = Math.Ceiling(width);
            }

            if (!string.IsNullOrEmpty(this.TagText))
            {
                // 그릴 때와 같은 셈이다 — 값의 폭과 뒤 표시의 폭을 따로 올림해 더한다. 합친 뒤 한 번만 올림하면 그릴 때 표시 자리를 먼저 잡고
                // 값에 남는 폭이 값 글자보다 소수점만큼 모자라, 제 폭을 다 받고도 값이 줄임표로 줄었다(2026-12-04 — 추가 의뢰 줄의 의뢰번호).
                width += (value.Length > 0 ? MiniGap : 0d)
                        + Math.Ceiling(GridInk.Text(this, this.TagText, MiniSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace + (2d * MiniPaddingX));
                height = Math.Max(height, GridInk.Line(this, MiniSize));
            }

            // 줄 높이가 정해져 있으면 그 높이를 다 쓴다 — 세로 자리는 그릴 때 정수 픽셀로 잡는다.
            if (!double.IsInfinity(availableSize.Height))
            {
                height = Math.Max(height, availableSize.Height);
            }

            width = UpToDevicePixel(Math.Ceiling(width), VisualTreeHelper.GetDpi(this).DpiScaleX);

            if (!double.IsInfinity(availableSize.Width))
            {
                width = Math.Min(width, availableSize.Width);
            }

            return new Size(width, height);
        }

        // 폭을 장치 픽셀 경계까지 올린다 — 배율이 100%가 아니면 WPF 가 요청 폭을 장치 픽셀로 반올림해 배치한다(51 DIP 는 150% 에서
        // 76.5px → 76px = 50.67 DIP). 내림으로 걸리면 그린 표시의 오른쪽 끝이 잘린다(2026-12-04, 코덱스 7e45b3da 검토).
        private static double UpToDevicePixel(double width, double scale)
        {
            return scale > 0d ? Math.Ceiling((width * scale) - 0.0001d) / scale : width;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            string value = this.Text ?? string.Empty;
            Shape shape = ShapeOf(this.Tone);
            double height = this.RenderSize.Height;
            double right = 0d;

            // 줄의 기준선 — 보통 글자를 세로 가운데에 놓았을 때의 자리다. 알약 · 배지 안 글자와 뒤 표시도 이 줄에 선다.
            double baseline = GridInk.CenteredBaseline(this, PlainSize, height);

            // 뒤 표시가 있으면 그 자리를 먼저 잡는다 — 값이 길거나 칸이 좁아도 표시가 칸 밖으로 밀리지 않고, 값의 글자가 남은 폭에서 줄어든다.
            FormattedText mini = string.IsNullOrEmpty(this.TagText)
                    ? null
                    : GridInk.Text(this, this.TagText, MiniSize, GridInk.Strong, GridInk.Brush(this, "Brush.Tone.AddedText"));
            double miniWidth = mini == null ? 0d : Math.Ceiling(mini.WidthIncludingTrailingWhitespace + (2d * MiniPaddingX));

            // 뒤 표시와 함께 그릴 때는 받은 폭을 정수로 내려 셈한다 — 값(알약 · 배지 포함)의 폭은 올림해 그리므로, 배율이 100%가 아니어서
            // 받은 폭에 소수가 있으면 올림한 값이 남은 폭을 넘어 표시의 오른쪽 끝이 잘렸다(2026-12-04, 코덱스 7e45b3da 검토).
            double room = mini == null || value.Length == 0
                    ? this.RenderSize.Width
                    : Math.Floor(this.RenderSize.Width + WidthSlack) - (MiniGap + miniWidth);
            bool valueFits = room > 0d;

            // 알약 · 배지는 좌우 여백과 줄임표 하나(값이 그보다 짧으면 값 전체)가 들어갈 자리가 있어야 그린다 — 뒤 표시가 있는데 그 자리가
            // 없으면 값은 빼고 표시만 그린다(알약이 배정된 폭보다 넓게 그려져 표시를 칸 밖으로 밀어냈다, 2026-12-04 코덱스 3562e11d 검토).
            if (valueFits && value.Length > 0 && mini != null && (shape == Shape.Pill || shape == Shape.Tag))
            {
                double least = Math.Min(
                        GridInk.Text(this, "\u2026", SizeKey(shape), GridInk.Strong, null).WidthIncludingTrailingWhitespace,
                        GridInk.Text(this, value, SizeKey(shape), GridInk.Strong, null).WidthIncludingTrailingWhitespace);
                valueFits = room - (2d * (shape == Shape.Pill ? PillPaddingX : TagPaddingX)) >= least;
            }

            if (value.Length > 0 && valueFits)
            {
                FormattedText text = GridInk.Text(
                        this, value, SizeKey(shape), shape != Shape.Plain ? GridInk.Strong : GridInk.Body, GridInk.Brush(this, ForegroundKey(this.Tone)));

                if (shape == Shape.Pill || shape == Shape.Tag)
                {
                    double paddingX = shape == Shape.Pill ? PillPaddingX : TagPaddingX;
                    double paddingY = shape == Shape.Pill ? PillPaddingY : TagPaddingY;
                    double boxHeight = GridInk.Line(this, SizeKey(shape)) + (2d * paddingY);
                    double top = Math.Floor((height - boxHeight) / 2d);
                    Trim(text, room - (2d * paddingX));
                    double width = Math.Ceiling(Math.Min(text.WidthIncludingTrailingWhitespace, Math.Max(0d, room - (2d * paddingX))) + (2d * paddingX));
                    double radius = shape == Shape.Pill ? boxHeight / 2d : TagRadius;

                    drawingContext.DrawRoundedRectangle(GridInk.Brush(this, BackgroundKey(this.Tone)), null, new Rect(0d, top, width, boxHeight), radius, radius);
                    baseline = top + paddingY + GridInk.Ascent(this, SizeKey(shape));
                    this.DrawFind(drawingContext, text, value, paddingX, baseline);
                    GridInk.Draw(drawingContext, text, paddingX, baseline);
                    right = width;
                }
                else
                {
                    Trim(text, room);
                    this.DrawFind(drawingContext, text, value, 0d, baseline);
                    GridInk.Draw(drawingContext, text, 0d, baseline);
                    right = Math.Ceiling(Math.Min(text.WidthIncludingTrailingWhitespace, room));
                }
            }

            if (mini != null)
            {
                double left = right > 0d ? right + MiniGap : 0d;
                double miniTop = baseline - GridInk.Ascent(this, MiniSize);

                drawingContext.DrawRoundedRectangle(
                        GridInk.Brush(this, "Brush.Tone.AddedBackground"), null,
                        new Rect(left, miniTop, miniWidth, GridInk.Line(this, MiniSize)), MiniRadius, MiniRadius);
                GridInk.Draw(drawingContext, mini, left + MiniPaddingX, baseline);
            }
        }

        // 글자가 주어진 폭을 넘으면 한 줄 줄임표로 줄인다.
        private static void Trim(FormattedText text, double width)
        {
            if (width > 0d && text.WidthIncludingTrailingWhitespace > width)
            {
                text.MaxTextWidth = width;
                text.MaxLineCount = 1;
                text.Trimming = TextTrimming.CharacterEllipsis;
            }
        }

        // 찾기 일치 구간 — 글자 뒤에 일치색을 깔고 그 구간의 글자색을 일치 글자색으로 바꾼다(글자 요소의 찾기 강조와 같은 색).
        private void DrawFind(DrawingContext drawingContext, FormattedText text, string value, double left, double baseline)
        {
            if (this.findKeyword.Length == 0)
            {
                return;
            }

            Brush background = GridInk.Brush(this, this.findCurrent ? "Brush.FindMatchCurrent" : "Brush.FindMatch");
            Brush foreground = GridInk.Brush(this, "Brush.OnFindMatch");
            Point origin = new Point(left, baseline - text.Baseline);
            int position = 0;

            while (position < value.Length)
            {
                int index = value.IndexOf(this.findKeyword, position, StringComparison.OrdinalIgnoreCase);

                if (index < 0)
                {
                    break;
                }

                Geometry area = text.BuildHighlightGeometry(origin, index, this.findKeyword.Length);

                if (area != null)
                {
                    drawingContext.DrawGeometry(background, null, area);
                }

                text.SetForegroundBrush(foreground, index, this.findKeyword.Length);
                position = index + this.findKeyword.Length;
            }
        }

        private static Shape ShapeOf(string tone)
        {
            switch (tone ?? string.Empty)
            {
                case GridTones.Fail:
                case GridTones.Run:
                case GridTones.Over:
                case GridTones.None:
                    return Shape.Pill;
                case GridTones.Tag:
                    return Shape.Tag;
                case GridTones.Strong:
                    return Shape.Strong;
                default:
                    return Shape.Plain;
            }
        }

        private static string SizeKey(Shape shape)
        {
            return shape == Shape.Pill ? PillSize : shape == Shape.Tag ? TagSize : PlainSize;
        }

        private static string ForegroundKey(string tone)
        {
            switch (tone ?? string.Empty)
            {
                case GridTones.Fail:
                    return "Brush.Tone.FailText";
                case GridTones.Run:
                    return "Brush.Tone.RunText";
                case GridTones.Over:
                    return "Brush.Tone.OverText";
                case GridTones.None:
                    return "Brush.Tone.NoneText";
                case GridTones.Tag:
                    return "Brush.Tone.TagText";
                case GridTones.Done:
                    return "Brush.List.TextDone";
                case GridTones.Skip:
                    return "Brush.List.TextSkip";
                default:
                    return "Brush.List.Text";
            }
        }

        private static string BackgroundKey(string tone)
        {
            switch (tone ?? string.Empty)
            {
                case GridTones.Fail:
                    return "Brush.Tone.FailBackground";
                case GridTones.Run:
                    return "Brush.Tone.RunBackground";
                case GridTones.Over:
                    return "Brush.Tone.OverBackground";
                case GridTones.Tag:
                    return "Brush.Tone.TagBackground";
                default:
                    return "Brush.Tone.NoneBackground";
            }
        }

        private enum Shape
        {
            Plain,
            Strong,
            Pill,
            Tag
        }
    }
}
