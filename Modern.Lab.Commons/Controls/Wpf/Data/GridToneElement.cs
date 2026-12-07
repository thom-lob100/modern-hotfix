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
    /// 칸이 폭 기준 값(<see cref="WidthValues"/>)을 선언하면 그 칸의 값은 모두 같은 상자를 잡는다(2026-12-05) — 알약 · 배지는 그 가운데
    /// 가장 넓은 글자까지 넓혀 칠하고(분류 배지의 글자는 가운데, 알약의 글자는 왼쪽), 보통 글자는 같은 폭의 상자를 잡되 칠하지 않고 알약 안
    /// 글자와 같은 자리에서 시작한다. 그래서 한 칸 안에서(칸의 정렬이 무엇이든) 알약의 글자와 보통 글자가 세로로 한 줄에 선다. 알약 안 글자는 보통 글자와 같은 크기 · 굵기다 —
    /// 굵은 글꼴은 숫자 1 의 폭이 좁아 같은 일시가 알약 안팎에서 다른 자리에 섰다.
    /// 값 앞의 표시(● · ○ · ✓ · ✕)는 모두 같은 폭의 자리에 놓는다(2026-12-05) — 진행 · 대기(● · ○)는 글자가 아니라 같은 크기의 원으로
    /// 그리고(두 글자가 서로 다른 글꼴에서 와 크기가 달랐다) 끝남 · 실패(✓ · ✕)는 제 글자 그대로 그 자리의 가운데에 놓는다. 뒤 글자의
    /// 자리가 줄마다 같다. 값의 글자(복사 · 찾기)는 그대로다.
    /// 뒤 표시에 상태 이름(<see cref="TagTone"/>)을 주면 옅은 노란 작은 표시 대신 그 상태색의 둥근 칩으로 그린다(2026-12-06) — 실패 수처럼
    /// 값 옆에 색으로 읽혀야 하는 표시다. 칩의 ✕ 는 선으로 그려 숫자 높이의 가운데에 놓고, 숫자 한두 자리는 같은 폭의 칩이 된다.
    /// </summary>
    internal sealed class GridToneElement : FrameworkElement
    {
        // 알약 — 글자 줄 위아래로 2, 좌우 여백 9, 양 끝이 반원이다(좌우 여백은 10 이었다 — 알약 안 글자를 보통 글자 크기로 키우면서
        // 가장 긴 일시 알약이 가장 좁은 단계 칸에 들어가게 1 줄였다, 2026-12-05).
        private const double PillPaddingY = 2d;
        private const double PillPaddingX = 9d;

        // 분류 배지 — 글자 줄 위아래로 1, 좌우 여백 7, 모서리 반지름 4.
        private const double TagPaddingY = 1d;
        private const double TagPaddingX = 7d;
        private const double TagRadius = 4d;

        // 글자 뒤 작은 표시 — 글자와 5 띄우고, 좌우 여백 5, 모서리 반지름 3. 높이는 제 글자 줄이다.
        private const double MiniGap = 5d;
        private const double MiniPaddingX = 5d;
        private const double MiniRadius = 3d;

        // 상태색 뒤 표시(칩, 2026-12-06) — 값과 6 띄우고, 좌우 여백 8, 양 끝이 반원이다. 높이는 분류 배지와 같다(글자 줄 위아래로 1).
        // 글자가 ✕ 와 빈칸으로 시작하면 ✕ 를 숫자 높이보다 위아래로 1씩 작은 선 두 개로 그리고 뒤 글자와 5 띄운다. 뒤 글자가 숫자
        // 한두 자리면 가장 넓은 두 자리 숫자의 폭까지 칩을 넓혀 칩 폭이 같고, 표시와 숫자는 그 안의 가운데에 놓는다. 세 자리부터는 제 폭이다.
        private const double ChipGap = 6d;
        private const double ChipPaddingX = 8d;
        private const double ChipMarkGap = 5d;
        private const double ChipMarkInset = 1d;
        private const int ChipDigits = 2;

        // 받은 폭을 정수로 내릴 때의 여유 — 부동소수 오차로 정수 폭이 한 픽셀 내려가지 않게 한다.
        private const double WidthSlack = 0.01d;

        // 값 앞의 표시 — 진행 · 대기 · 끝남 · 실패. 잴 때와 그릴 때는 이 글자 대신 자리 글자를 놓고(보이지 않게 그린다) 그 자리 가운데에
        // 표시를 그린다 — 길이가 같아 찾기 구간의 번호가 그대로이고, 네 표시의 폭이 같아 뒤 글자의 자리가 같다. 진행 · 대기는 원이다 —
        // 지름은 글자 크기에 비례하고(정수 픽셀) 세로로는 알약(알약이 아니면 줄)의 가운데에 놓는다. 빈 원의 선 두께 1.5.
        private const char RunningMark = '●';
        private const char WaitingMark = '○';
        private const char PassedMark = '✓';
        private const char FailedMark = '✕';
        private const string MarkSlot = "O";
        private const double MarkRatio = 0.64d;
        private const double MarkStroke = 1.5d;

        private const string PlainSize = "Font.Size.List";
        private const string PillSize = "Font.Size.ListPill";
        private const string TagSize = "Font.Size.ListTag";
        private const string MiniSize = "Font.Size.ListMini";
        private const string ChipSize = TagSize;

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

        /// <summary>
        /// 글자 뒤 표시의 상태 이름(<see cref="GridTones"/>, 칸 정의의 <c>ToneTagTone</c>) — 비면 옅은 노란 작은 표시이고, 주면 그 상태색의
        /// 둥근 칩이다(모르는 이름은 회색 칩).
        /// </summary>
        public static readonly DependencyProperty TagToneProperty =
            DependencyProperty.Register(
                "TagTone",
                typeof(string),
                typeof(GridToneElement),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>알약 · 배지의 폭 기준 값 — 세미콜론 · 쉼표로 나눈 글자들이다(칸 정의의 <c>BadgeWidthValues</c>). 비면 값의 글자 폭 그대로다.</summary>
        public static readonly DependencyProperty WidthValuesProperty =
            DependencyProperty.Register(
                "WidthValues",
                typeof(string),
                typeof(GridToneElement),
                new FrameworkPropertyMetadata(
                        string.Empty,
                        FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                        OnWidthValuesChanged));

        // 찾기 강조 — 검색어(없으면 빈 값)와 이 칸이 지금 일치인지. 찾기 담당(GridFindController)이 넣고 걷는다.
        private string findKeyword = string.Empty;
        private bool findCurrent;

        // 폭 기준 값을 나눈 것 — 값이 바뀔 때 한 번 나눈다.
        private string[] widthSamples = new string[0];

        // 폭 기준 값의 가장 넓은 폭 — 기준 값 · 글꼴 · 크기 · 굵기 · 배율로 만든 열쇠마다 한 번만 잰다(모든 칸이 함께 쓴다).
        private static readonly System.Collections.Generic.Dictionary<string, double> SampleWidths =
                new System.Collections.Generic.Dictionary<string, double>(StringComparer.Ordinal);
        private static readonly object SampleGate = new object();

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

        public string TagTone
        {
            get { return (string)this.GetValue(TagToneProperty); }
            set { this.SetValue(TagToneProperty, value); }
        }

        public string WidthValues
        {
            get { return (string)this.GetValue(WidthValuesProperty); }
            set { this.SetValue(WidthValuesProperty, value); }
        }

        // 뒤 표시를 상태색 칩으로 그리는가 — 표시 글자와 상태 이름이 모두 있을 때다.
        private bool HasChip
        {
            get { return !string.IsNullOrEmpty(this.TagText) && !string.IsNullOrEmpty(this.TagTone); }
        }

        private static void OnWidthValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((GridToneElement)d).widthSamples = GridColumnFactory.SplitWidthValues(e.NewValue as string).ToArray();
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
                width = ValueWidth(this, value, shape, this.WidthValues, this.widthSamples);
                height = GridInk.Line(this, SizeKey(shape));

                if (shape == Shape.Pill)
                {
                    height += 2d * PillPaddingY;
                }
                else if (shape == Shape.Tag)
                {
                    height += 2d * TagPaddingY;
                }
            }

            if (this.HasChip)
            {
                // 상태색 칩 — 그릴 때와 같은 폭(올림한 값)을 값 뒤에 더한다.
                width += TagWidth(this, this.TagText, true, value.Length > 0);
                height = Math.Max(height, GridInk.Line(this, ChipSize) + (2d * TagPaddingY));
            }
            else if (!string.IsNullOrEmpty(this.TagText))
            {
                // 그릴 때와 같은 셈이다 — 값의 폭과 뒤 표시의 폭을 따로 올림해 더한다. 합친 뒤 한 번만 올림하면 그릴 때 표시 자리를 먼저 잡고
                // 값에 남는 폭이 값 글자보다 소수점만큼 모자라, 제 폭을 다 받고도 값이 줄임표로 줄었다(2026-12-04 — 추가 의뢰 줄의 의뢰번호).
                width += TagWidth(this, this.TagText, false, value.Length > 0);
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

        // 칸 하나가 제 내용을 다 보이려면 받아야 하는 폭 — 요소가 제 폭을 재는 셈(MeasureOverride) 그대로다. 자동 칸 폭
        // (GridAutoFitMeasurer)이 쓴다 — 글자 폭에 어림 여백을 더해 재던 때에는 뒤 표시가 빠져 칩 옆의 값이 줄임표로 줄었고, 뒤 표시가
        // 없는 칸은 필요보다 넓었다(2026-12-07, 현장 보고). 글꼴 · 토큰은 owner(그 요소를 담는 그리드)에서 읽는다.
        internal static double WidthOf(
                FrameworkElement owner, string value, string tone, string tag, string tagTone, string widthValues, string[] samples)
        {
            string text = value ?? string.Empty;
            double width = text.Length == 0
                    ? 0d
                    : ValueWidth(owner, text, ShapeOf(tone), widthValues ?? string.Empty, samples ?? new string[0]);
            width += TagWidth(owner, tag, !string.IsNullOrEmpty(tag) && !string.IsNullOrEmpty(tagTone), text.Length > 0);
            return UpToDevicePixel(Math.Ceiling(width), VisualTreeHelper.GetDpi(owner).DpiScaleX);
        }

        // 값이 차지하는 폭(올림) — 알약 · 배지는 좌우 여백을 넣고, 폭 기준 값이 있으면 그 가운데 가장 넓은 글자의 폭까지 넓힌다.
        private static double ValueWidth(FrameworkElement owner, string value, Shape shape, string widthValues, string[] samples)
        {
            double width = GridInk.Text(owner, LayoutText(value), SizeKey(shape), WeightKey(shape), null).WidthIncludingTrailingWhitespace;

            if (shape == Shape.Pill)
            {
                width = Math.Max(width, SampleWidth(owner, widthValues, samples, shape)) + (2d * PillPaddingX);
            }
            else if (shape == Shape.Tag)
            {
                width = Math.Max(width, SampleWidth(owner, widthValues, samples, shape)) + (2d * TagPaddingX);
            }
            else if (samples.Length > 0)
            {
                // 폭 기준 값이 있는 칸의 보통 글자 — 알약과 같은 폭의 상자를 잡는다(칠하지 않는다). 칸이 가운데 · 오른쪽 정렬이어도
                // 알약과 같은 자리에 놓여 글자가 같은 자리에서 시작한다(왼쪽 여백만 더하면 정렬에 따라 자리가 달라졌다).
                width = Math.Max(width, SampleWidth(owner, widthValues, samples, shape)) + (2d * PillPaddingX);
            }

            return Math.Ceiling(width);
        }

        // 뒤 표시가 값 뒤에 더 쓰는 폭 — 값과의 간격(값이 있을 때)과 제 폭(올림)이다. 글꼴 · 토큰은 owner 에서 읽는다
        // (요소 자신이거나 그 요소를 담는 그리드다).
        private static double TagWidth(FrameworkElement owner, string tag, bool chip, bool afterValue)
        {
            if (string.IsNullOrEmpty(tag))
            {
                return 0d;
            }

            if (chip)
            {
                return (afterValue ? ChipGap : 0d) + ChipWidth(owner, tag);
            }

            return (afterValue ? MiniGap : 0d)
                    + Math.Ceiling(GridInk.Text(owner, tag, MiniSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace + (2d * MiniPaddingX));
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
            // 뒤 표시는 옅은 노란 작은 표시이거나 상태색 칩이다 — 둘 다 같은 자리 셈(값과의 간격 + 제 폭)을 쓴다.
            bool chip = this.HasChip;
            FormattedText mini = chip || string.IsNullOrEmpty(this.TagText)
                    ? null
                    : GridInk.Text(this, this.TagText, MiniSize, GridInk.Strong, GridInk.Brush(this, "Brush.Tone.AddedText"));
            double miniWidth = mini == null ? 0d : Math.Ceiling(mini.WidthIncludingTrailingWhitespace + (2d * MiniPaddingX));
            bool tagged = chip || mini != null;
            double tagGap = chip ? ChipGap : MiniGap;
            double tagWidth = chip ? ChipWidth(this, this.TagText) : miniWidth;

            // 뒤 표시와 함께 그릴 때는 받은 폭을 정수로 내려 셈한다 — 값(알약 · 배지 포함)의 폭은 올림해 그리므로, 배율이 100%가 아니어서
            // 받은 폭에 소수가 있으면 올림한 값이 남은 폭을 넘어 표시의 오른쪽 끝이 잘렸다(2026-12-04, 코덱스 7e45b3da 검토).
            double room = !tagged || value.Length == 0
                    ? this.RenderSize.Width
                    : Math.Floor(this.RenderSize.Width + WidthSlack) - (tagGap + tagWidth);
            bool valueFits = room > 0d;

            // 알약 · 배지는 좌우 여백과 줄임표 하나(값이 그보다 짧으면 값 전체)가 들어갈 자리가 있어야 그린다 — 뒤 표시가 있는데 그 자리가
            // 없으면 값은 빼고 표시만 그린다(알약이 배정된 폭보다 넓게 그려져 표시를 칸 밖으로 밀어냈다, 2026-12-04 코덱스 3562e11d 검토).
            // 상자를 잡는 값 — 알약 · 배지와, 폭 기준 값이 있는 칸의 보통 글자(바탕은 칠하지 않는다).
            bool painted = shape == Shape.Pill || shape == Shape.Tag;
            bool boxed = painted || this.widthSamples.Length > 0;
            double paddingX = shape == Shape.Tag ? TagPaddingX : PillPaddingX;

            // 값의 글자는 한 번만 조판한다 — 들어가는지 재는 폭과 그리는 글자가 같은 것이다(폭을 따로 재면 칸을 그릴 때마다 같은 값을
            // 두세 번 조판했다, 2026-12-05 코덱스 e7a72bcc 검토). 폭은 줄이기 전의 값이다.
            FormattedText text = valueFits && value.Length > 0
                    ? GridInk.Text(this, LayoutText(value), SizeKey(shape), WeightKey(shape), GridInk.Brush(this, ForegroundKey(this.Tone)))
                    : null;
            double valueWidth = text == null ? 0d : text.WidthIncludingTrailingWhitespace;

            if (text != null && tagged && boxed)
            {
                valueFits = this.Holds(room - (2d * paddingX), valueWidth, shape);
            }

            // 칠하지 않는 상자(폭 기준 값이 있는 칸의 보통 글자)가 글자를 놓을 폭 — 뒤 표시가 있으면 상자의 양쪽 여백을 뺀 폭이고(뒤 표시는
            // 상자 뒤에 선다), 뒤 표시가 없으면 왼쪽 여백만 뺀 폭이다: 오른쪽 여백은 칠하지 않는 빈 자리라 칸이 좁으면 그 자리부터 글자에
            // 내준다(양쪽을 다 빼면 들어갈 수 있는 값도 빈칸이 됐다). 그 폭이 없으면 값을 그리지 않는다 — 줄일 폭이 0 이면 글자가 줄지 않고
            // 그대로 그려진다.
            double plainInner = Math.Max(0d, room - (tagged ? 2d * paddingX : paddingX));

            // 그 폭에 값 전체도 줄임표 하나도 들어가지 않으면 그리지 않는다 — 폭이 조금 남았다고 그리면 잘린 점 하나만 보였다. 뒤 표시가
            // 있는 칸은 위에서 같은 폭(상자의 양쪽 여백을 뺀 폭)으로 이미 가렸다.
            if (valueFits && text != null && !tagged && boxed && !painted)
            {
                valueFits = this.Holds(plainInner, valueWidth, shape);
            }

            if (text != null && valueFits)
            {
                bool marked = HasMark(value);

                if (painted)
                {
                    double paddingY = shape == Shape.Pill ? PillPaddingY : TagPaddingY;
                    double boxHeight = GridInk.Line(this, SizeKey(shape)) + (2d * paddingY);

                    // 글자의 기준선은 줄 가운데에 놓은 줄 상자의 자리 그대로다 — 보통 글자와 같은 줄에 선다. 상자(바탕)는 그 줄 상자가 아니라
                    // 숫자가 차지하는 자리(기준선 위 숫자 높이, 정수 픽셀)의 위아래에 같은 여백을 둔다(2026-12-05): 줄 상자는 내림 몫이 있어,
                    // 줄 상자에 맞추면 숫자가 알약의 가운데보다 1픽셀쯤 아래에 앉았다. 여백이 홀수면 남는 1픽셀은 아래에 둔다.
                    baseline = Math.Floor((height - boxHeight) / 2d) + paddingY + GridInk.Ascent(this, SizeKey(shape));
                    double cap = this.CapHeight(shape);
                    double top = baseline - cap - Math.Floor((boxHeight - cap) / 2d);
                    double inner = Math.Max(0d, room - (2d * paddingX));
                    Trim(text, room - (2d * paddingX));

                    // 상자 안 폭 — 글자의 폭을 칸이 선언한 폭 기준까지 넓히되 남은 자리를 넘지 않는다(뒤 표시의 자리는 이미 뺐다).
                    // 분류 배지의 글자는 그 안의 가운데(정수 픽셀)에, 알약의 글자는 왼쪽 여백 바로 뒤에 놓는다 — 알약은 표시와 글자의 시작
                    // 자리가 줄마다 같아야 한다. 찾기 강조도 같은 자리에서 시작한다.
                    double shown = Math.Min(text.WidthIncludingTrailingWhitespace, inner);
                    double boxText = Math.Min(Math.Max(shown, SampleWidth(this, this.WidthValues, this.widthSamples, shape)), inner);
                    double width = Math.Ceiling(boxText + (2d * paddingX));
                    double textLeft = shape == Shape.Tag ? paddingX + Math.Floor((boxText - shown) / 2d) : paddingX;
                    double radius = shape == Shape.Pill ? boxHeight / 2d : TagRadius;

                    drawingContext.DrawRoundedRectangle(GridInk.Brush(this, BackgroundKey(this.Tone)), null, new Rect(0d, top, width, boxHeight), radius, radius);
                    this.DrawValue(drawingContext, text, value, marked, textLeft, baseline, shape);
                    right = width;
                }
                else if (boxed)
                {
                    // 폭 기준 값이 있는 칸의 보통 글자 — 알약과 같은 상자를 잡되 칠하지 않고, 글자는 알약 안 글자와 같은 자리(왼쪽 여백
                    // 바로 뒤)에서 시작한다. 뒤 표시는 그 상자 뒤에 선다.
                    Trim(text, plainInner);
                    double shown = Math.Min(text.WidthIncludingTrailingWhitespace, plainInner);
                    double boxText = Math.Min(Math.Max(shown, SampleWidth(this, this.WidthValues, this.widthSamples, shape)), plainInner);
                    this.DrawValue(drawingContext, text, value, marked, paddingX, baseline, shape);
                    right = Math.Ceiling(boxText + (2d * paddingX));
                }
                else
                {
                    Trim(text, room);
                    this.DrawValue(drawingContext, text, value, marked, 0d, baseline, shape);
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
            else if (chip)
            {
                this.DrawChip(drawingContext, right > 0d ? right + ChipGap : 0d, tagWidth, baseline);
            }
        }

        // 상태색 칩 — 글자의 기준선은 값의 글자와 같은 줄이고, 상자는 숫자가 차지하는 자리(기준선 위 숫자 높이)의 위아래에 같은 여백을 둔다
        // (알약과 같은 규칙). ✕ 는 글자가 아니라 선 두 개로, 숫자 높이의 정확한 가운데에 그린다 — 글꼴의 ✕ 글자는 다른 글꼴에서 와
        // 높이와 굵기가 숫자와 맞지 않는다. 표시와 숫자는 칩 안의 가운데(정수 픽셀)에 놓는다.
        private void DrawChip(DrawingContext drawingContext, double left, double width, double baseline)
        {
            string tag = this.TagText ?? string.Empty;
            bool marked = ChipMarked(tag);
            string label = ChipLabel(tag);
            Brush foreground = GridInk.Brush(this, ForegroundKey(this.TagTone));
            double boxHeight = GridInk.Line(this, ChipSize) + (2d * TagPaddingY);
            double cap = CapHeightOf(this, ChipSize);
            double top = baseline - cap - Math.Floor((boxHeight - cap) / 2d);

            drawingContext.DrawRoundedRectangle(
                    GridInk.Brush(this, BackgroundKey(this.TagTone)), null, new Rect(left, top, width, boxHeight), boxHeight / 2d, boxHeight / 2d);

            FormattedText text = label.Length == 0 ? null : GridInk.Text(this, label, ChipSize, GridInk.Strong, foreground);
            double side = marked ? cap : 0d;
            double gap = marked && text != null ? ChipMarkGap : 0d;
            double content = side + gap + (text == null ? 0d : text.WidthIncludingTrailingWhitespace);
            double x = left + Math.Max(0d, Math.Floor((width - content) / 2d));

            if (marked)
            {
                double near = x + ChipMarkInset;
                double far = x + side - ChipMarkInset;
                double high = baseline - cap + ChipMarkInset;
                double low = baseline - ChipMarkInset;
                Pen pen = new Pen(foreground, MarkStroke);
                pen.StartLineCap = PenLineCap.Round;
                pen.EndLineCap = PenLineCap.Round;
                pen.Freeze();
                drawingContext.DrawLine(pen, new Point(near, high), new Point(far, low));
                drawingContext.DrawLine(pen, new Point(far, high), new Point(near, low));
            }

            if (text != null)
            {
                GridInk.Draw(drawingContext, text, x + side + gap, baseline);
            }
        }

        // 칩의 폭 — 표시(숫자 높이만 한 자리)와 간격, 글자, 좌우 여백이다. 글자가 숫자 한두 자리면 가장 넓은 두 자리 숫자의 폭으로 센다 —
        // 한 자리와 두 자리의 칩 폭이 같아 줄마다 칩의 끝이 맞는다. 잴 때와 그릴 때 같은 값(올림)을 쓴다.
        private static double ChipWidth(FrameworkElement owner, string tag)
        {
            bool marked = ChipMarked(tag);
            string label = ChipLabel(tag);
            double labelWidth = label.Length == 0
                    ? 0d
                    : GridInk.Text(owner, label, ChipSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace;

            if (IsShortNumber(label))
            {
                labelWidth = Math.Max(labelWidth, WidestDigits(owner));
            }

            double side = marked ? CapHeightOf(owner, ChipSize) : 0d;
            double gap = marked && label.Length > 0 ? ChipMarkGap : 0d;
            return Math.Ceiling(side + gap + labelWidth + (2d * ChipPaddingX));
        }

        // 칩 글자가 ✕ 표시로 시작하는가 — 표시 하나뿐이거나 표시 뒤에 빈칸이 온다(값 앞의 표시와 같은 규칙).
        private static bool ChipMarked(string tag)
        {
            return tag.Length > 0 && tag[0] == FailedMark && (tag.Length == 1 || tag[1] == ' ');
        }

        // 칩에 글자로 그릴 부분 — 표시와 그 뒤 빈칸을 뺀 나머지다.
        private static string ChipLabel(string tag)
        {
            if (!ChipMarked(tag))
            {
                return tag;
            }

            return tag.Length > 2 ? tag.Substring(2) : string.Empty;
        }

        // 숫자 한두 자리인가 — 칩 폭을 두 자리 숫자의 폭으로 맞출 글자다.
        private static bool IsShortNumber(string label)
        {
            if (label.Length == 0 || label.Length > ChipDigits)
            {
                return false;
            }

            foreach (char letter in label)
            {
                if (letter < '0' || letter > '9')
                {
                    return false;
                }
            }

            return true;
        }

        // 가장 넓은 두 자리 숫자의 폭 — 글꼴 · 크기 · 굵기 · 배율 · 화면 언어마다 한 번만 잰다(폭 기준 값의 사전을 함께 쓴다 — 열쇠의
        // 머리가 달라 섞이지 않는다). 숫자 폭이 같은 글꼴이면 00 의 폭이다.
        private static double WidestDigits(FrameworkElement owner)
        {
            object weight = owner.TryFindResource(GridInk.Strong);
            string key = "\u0001digits"
                    + "|" + System.Windows.Documents.TextElement.GetFontFamily(owner).Source
                    + "|" + GridInk.Size(owner, ChipSize).ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + (weight == null ? string.Empty : weight.ToString())
                    + "|" + VisualTreeHelper.GetDpi(owner).PixelsPerDip.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + TextOptions.GetTextFormattingMode(owner)
                    + "|" + System.Globalization.CultureInfo.CurrentUICulture.Name;
            double widest;

            lock (SampleGate)
            {
                if (SampleWidths.TryGetValue(key, out widest))
                {
                    return widest;
                }
            }

            widest = 0d;

            for (int digit = 0; digit <= 9; digit++)
            {
                string sample = new string((char)('0' + digit), ChipDigits);
                widest = Math.Max(widest, GridInk.Text(owner, sample, ChipSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace);
            }

            lock (SampleGate)
            {
                SampleWidths[key] = widest;
            }

            return widest;
        }

        // 그 상태 이름의 값 글자를 재는 조건을 한 글자로 — 글꼴 · 크기 · 굵기 · 배율 · 조판 방식 · 화면 언어. 이 글자가 같으면 같은 글자의
        // 폭이 같다(자동 칸 폭이 한 번 잰 결과를 다시 쓸 때의 열쇠다).
        internal static string InkKey(FrameworkElement owner, string tone)
        {
            Shape shape = ShapeOf(tone);
            object weight = owner.TryFindResource(WeightKey(shape));
            return System.Windows.Documents.TextElement.GetFontFamily(owner).Source
                    + "|" + GridInk.Size(owner, SizeKey(shape)).ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + (weight == null ? string.Empty : weight.ToString())
                    + "|" + VisualTreeHelper.GetDpi(owner).PixelsPerDip.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + TextOptions.GetTextFormattingMode(owner)
                    + "|" + System.Globalization.CultureInfo.CurrentUICulture.Name;
        }

        // 값의 글자를 그린다 — 찾기 강조를 깔고 글자를 그린 뒤, 값 앞에 표시가 있으면 그 자리에 표시를 그린다. 자리 글자는 보이지 않게
        // 둔다(찾기 강조가 그 글자의 색을 바꿔도 다시 지운다). 표시 글자가 찾기에 걸렸으면 표시도 찾기 글자색이다 — 찾기 바탕 위에서
        // 상태색 표시는 잘 보이지 않는다.
        private void DrawValue(DrawingContext drawingContext, FormattedText text, string value, bool marked, double left, double baseline, Shape shape)
        {
            bool firstMatched = this.DrawFind(drawingContext, text, value, left, baseline);

            if (marked)
            {
                text.SetForegroundBrush(Brushes.Transparent, 0, 1);
            }

            GridInk.Draw(drawingContext, text, left, baseline);

            if (marked)
            {
                this.DrawMark(drawingContext, text, value[0], left, baseline, shape, firstMatched);
            }
        }

        // 값 앞의 표시 — 자리 글자가 놓인 칸의 가운데에 그린다. 진행(채운 원) · 대기(빈 원)는 같은 지름의 원이고 세로로는 숫자가 차지하는
        // 자리(기준선 위 숫자 높이)의 정확한 가운데에 놓는다 — 알약의 가운데이기도 하다. 지름은 숫자 높이와 짝(홀 · 짝)을 맞춘다: 짝이
        // 다르면 가운데가 반 픽셀에 걸려 원이 한쪽으로 치우쳐 보였다. 끝남 · 실패는 제 글자를 그 자리의 가운데에, 글자의 기준선에 놓는다.
        // 글자가 줄임표로 줄어 자리 글자가 그려지지 않았으면(영역이 없거나 폭이 0 이다) 그리지 않는다 — 폭 0 인 영역에 그리면 표시가
        // 왼쪽 여백으로 넘어갔다.
        private void DrawMark(DrawingContext drawingContext, FormattedText text, char mark, double left, double baseline, Shape shape, bool matched)
        {
            Geometry slot = text.BuildHighlightGeometry(new Point(left, baseline - text.Baseline), 0, 1);

            if (slot == null || slot.Bounds.IsEmpty || slot.Bounds.Width <= 0d)
            {
                return;
            }

            Rect box = slot.Bounds;

            if (mark == PassedMark || mark == FailedMark)
            {
                FormattedText glyph = GridInk.Text(
                        this, mark.ToString(), SizeKey(shape), WeightKey(shape),
                        GridInk.Brush(this, matched ? "Brush.OnFindMatch" : ForegroundKey(this.Tone)));
                GridInk.Draw(drawingContext, glyph, Math.Round(box.Left + ((box.Width - glyph.WidthIncludingTrailingWhitespace) / 2d)), baseline);
                return;
            }

            double cap = this.CapHeight(shape);
            double diameter = Math.Round(GridInk.Size(this, SizeKey(shape)) * MarkRatio);

            if (((int)(cap - diameter)) % 2 != 0)
            {
                diameter -= 1d;
            }

            double circleLeft = Math.Round(box.Left + ((box.Width - diameter) / 2d));
            double circleTop = baseline - cap + ((cap - diameter) / 2d);
            Point center = new Point(circleLeft + (diameter / 2d), circleTop + (diameter / 2d));
            Brush brush = GridInk.Brush(this, matched ? "Brush.OnFindMatch" : MarkKey(this.Tone));

            if (mark == RunningMark)
            {
                drawingContext.DrawEllipse(brush, null, center, diameter / 2d, diameter / 2d);
                return;
            }

            Pen pen = new Pen(brush, MarkStroke);
            pen.Freeze();
            drawingContext.DrawEllipse(null, pen, center, (diameter - MarkStroke) / 2d, (diameter - MarkStroke) / 2d);
        }

        // 값이 표시(진행 · 대기 · 끝남 · 실패)로 시작하는지 — 표시 하나뿐이거나 표시 뒤에 빈칸이 온다.
        private static bool HasMark(string value)
        {
            return value.Length > 0
                    && (value[0] == RunningMark || value[0] == WaitingMark || value[0] == PassedMark || value[0] == FailedMark)
                    && (value.Length == 1 || value[1] == ' ');
        }

        // 잴 때와 그릴 때 쓰는 글자 — 표시가 있으면 그 글자를 자리 글자로 바꾼다(길이는 같다).
        private static string LayoutText(string value)
        {
            return HasMark(value) ? MarkSlot + value.Substring(1) : value;
        }

        // 칸이 선언한 폭 기준 값 가운데 가장 넓은 글자의 폭 — 선언이 없으면 0. 기준 값도 표시로 시작하면 자리 글자로 잰다.
        private static double SampleWidth(FrameworkElement owner, string widthValues, string[] samples, Shape shape)
        {
            if (samples.Length == 0)
            {
                return 0d;
            }

            // 같은 기준 값 · 글꼴 · 크기 · 굵기 · 배율 · 화면 언어(글자를 잴 때 쓰는 문화권)면 폭이 같다 — 칸마다 · 잴 때와 그릴 때마다
            // 다시 조판하지 않게 한 번 잰 값을 함께 쓴다. 화면마다 UI 스레드가 다를 수 있어 사전은 잠가서 읽고 쓴다(재는 일은 잠그지 않는다).
            object weight = owner.TryFindResource(WeightKey(shape));
            string key = widthValues
                    + "|" + System.Windows.Documents.TextElement.GetFontFamily(owner).Source
                    + "|" + GridInk.Size(owner, SizeKey(shape)).ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + (weight == null ? string.Empty : weight.ToString())
                    + "|" + VisualTreeHelper.GetDpi(owner).PixelsPerDip.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                    + "|" + TextOptions.GetTextFormattingMode(owner)
                    + "|" + System.Globalization.CultureInfo.CurrentUICulture.Name;
            double widest;

            lock (SampleGate)
            {
                if (SampleWidths.TryGetValue(key, out widest))
                {
                    return widest;
                }
            }

            widest = 0d;

            foreach (string sample in samples)
            {
                widest = Math.Max(
                        widest, GridInk.Text(owner, LayoutText(sample), SizeKey(shape), WeightKey(shape), null).WidthIncludingTrailingWhitespace);
            }

            lock (SampleGate)
            {
                SampleWidths[key] = widest;
            }

            return widest;
        }

        // 숫자 · 대문자의 높이(정수 픽셀) — 글꼴의 대문자 높이 비율에 글자 크기를 곱해 반올림한다(비율을 모르면 0.7).
        private double CapHeight(Shape shape)
        {
            return CapHeightOf(this, SizeKey(shape));
        }

        // 글자 크기 토큰으로 잰 숫자 · 대문자의 높이(정수 픽셀) — 칩은 모양(Shape)이 아니라 제 글자 크기로 잰다.
        private static double CapHeightOf(FrameworkElement owner, string sizeKey)
        {
            Typeface typeface = new Typeface(
                    System.Windows.Documents.TextElement.GetFontFamily(owner), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            double ratio = typeface.CapsHeight;
            return Math.Round(GridInk.Size(owner, sizeKey) * (ratio > 0d ? ratio : 0.7d));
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

        // 그 폭에 값 전체나 줄임표 하나가 들어가는가 — 줄임표의 폭은 값이 넘칠 때만 잰다(들어가는 값은 더 재지 않는다).
        private bool Holds(double width, double valueWidth, Shape shape)
        {
            return width >= valueWidth
                    || width >= GridInk.Text(this, "\u2026", SizeKey(shape), WeightKey(shape), null).WidthIncludingTrailingWhitespace;
        }

        // 찾기 일치 구간 — 글자 뒤에 일치색을 깔고 그 구간의 글자색을 일치 글자색으로 바꾼다(글자 요소의 찾기 강조와 같은 색).
        // 첫 글자가 일치 구간에 들었는지를 돌려준다(값 앞의 표시를 찾기 글자색으로 그릴지 정한다).
        private bool DrawFind(DrawingContext drawingContext, FormattedText text, string value, double left, double baseline)
        {
            bool firstMatched = false;

            if (this.findKeyword.Length == 0)
            {
                return firstMatched;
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
                firstMatched = firstMatched || index == 0;
                position = index + this.findKeyword.Length;
            }

            return firstMatched;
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
                case GridTones.Tag2:
                case GridTones.Tag3:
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

        // 굵기 — 굵은 글자 · 분류 배지는 굵게, 보통 글자와 알약 안 글자는 보통 굵기다(알약은 보통 글자와 숫자의 자리가 같아야 한다).
        private static string WeightKey(Shape shape)
        {
            return shape == Shape.Strong || shape == Shape.Tag ? GridInk.Strong : GridInk.Body;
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
                case GridTones.Tag2:
                    return "Brush.Tone.Tag2Text";
                case GridTones.Tag3:
                    return "Brush.Tone.Tag3Text";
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
                case GridTones.Tag2:
                    return "Brush.Tone.Tag2Background";
                case GridTones.Tag3:
                    return "Brush.Tone.Tag3Background";
                default:
                    return "Brush.Tone.NoneBackground";
            }
        }

        // 진행 · 대기 표시의 색 — 진행 · 대기 알약은 띠의 진행 네모 색, 오래 머문 알약은 띠의 오래 머묾 네모 색이다. 그 밖은 글자색이다.
        private static string MarkKey(string tone)
        {
            switch (tone ?? string.Empty)
            {
                case GridTones.Run:
                    return "Brush.Tone.SquareRun";
                case GridTones.Over:
                    return "Brush.Tone.SquareOver";
                default:
                    return ForegroundKey(tone);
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
