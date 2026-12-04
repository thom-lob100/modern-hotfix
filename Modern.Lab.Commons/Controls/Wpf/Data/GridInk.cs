using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 직접 그리는 그리드 그림(상태 칸 <see cref="GridToneElement"/> · 목록 모양의 띠 <see cref="GridBandStripElement"/>)의 글자 도구(2026-12-04).
    /// 글자의 줄 높이와 기준선을 정수 픽셀로 셈한다 — 글꼴의 오름 · 내림을 각각 반올림해 더한 값이 줄 높이이고, 상자 안 글자의 기준선은
    /// 내림한 자리다. 가운데 맞춤이 반 픽셀에 걸려도 알약 · 배지 · 글자가 같은 규칙으로 한 픽셀씩 흔들리지 않는다.
    /// </summary>
    internal static class GridInk
    {
        /// <summary>토큰의 글자 크기 — 없으면 물려받은 글자 크기.</summary>
        internal static double Size(FrameworkElement owner, string sizeKey)
        {
            object size = owner.TryFindResource(sizeKey);
            return size is double ? (double)size : TextElement.GetFontSize(owner);
        }

        /// <summary>글자의 오름(기준선 위 높이) — 정수 픽셀.</summary>
        internal static double Ascent(FrameworkElement owner, string sizeKey)
        {
            return Math.Round(Size(owner, sizeKey) * TextElement.GetFontFamily(owner).Baseline);
        }

        /// <summary>한 줄의 높이 — 오름과 내림을 각각 반올림해 더한 정수 픽셀.</summary>
        internal static double Line(FrameworkElement owner, string sizeKey)
        {
            FontFamily family = TextElement.GetFontFamily(owner);
            double size = Size(owner, sizeKey);
            return Math.Round(size * family.Baseline) + Math.Round(size * (family.LineSpacing - family.Baseline));
        }

        /// <summary>높이 <paramref name="height"/> 의 칸에 세로 가운데로 놓은 한 줄 글자의 기준선(칸 위에서부터, 정수 픽셀).</summary>
        internal static double CenteredBaseline(FrameworkElement owner, string sizeKey, double height)
        {
            return Math.Floor(((height - Line(owner, sizeKey)) / 2d) + Ascent(owner, sizeKey));
        }

        internal const string Body = "Font.Weight.Body";
        internal const string Strong = "Font.Weight.Emphasis";
        internal const string Heavy = "Font.Weight.Heavy";

        /// <summary>그릴 글자 — 크기와 굵기는 토큰이다(굵기: <see cref="Body"/> · <see cref="Strong"/> · <see cref="Heavy"/>).</summary>
        internal static FormattedText Text(FrameworkElement owner, string value, string sizeKey, string weightKey, Brush brush)
        {
            object weight = owner.TryFindResource(weightKey);
            Typeface typeface = new Typeface(
                    TextElement.GetFontFamily(owner),
                    FontStyles.Normal,
                    weight is FontWeight ? (FontWeight)weight : FontWeights.Normal,
                    FontStretches.Normal);

            return new FormattedText(
                    value ?? string.Empty,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    Size(owner, sizeKey),
                    brush ?? Brushes.Black,
                    null,
                    TextOptions.GetTextFormattingMode(owner),
                    VisualTreeHelper.GetDpi(owner).PixelsPerDip);
        }

        /// <summary>글자를 기준선 자리에 그린다.</summary>
        internal static void Draw(DrawingContext drawingContext, FormattedText text, double left, double baseline)
        {
            drawingContext.DrawText(text, new Point(left, baseline - text.Baseline));
        }

        /// <summary>토큰의 브러시 — 없으면 투명.</summary>
        internal static Brush Brush(FrameworkElement owner, string key)
        {
            Brush brush = owner.TryFindResource(key) as Brush;
            return brush ?? Brushes.Transparent;
        }
    }

    /// <summary>
    /// 직접 그리는 그림의 화면 낭독기 노출(2026-12-04) — 글자 요소가 없는 그림(상태 칸 · 목록 모양의 띠)이 그린 글자를 글자 한 덩어리로
    /// 읽힌다. 읽을 글자는 그림이 그릴 때와 같은 값에서 만든다.
    /// </summary>
    internal sealed class GridInkPeer : FrameworkElementAutomationPeer
    {
        private readonly Func<string> text;

        internal GridInkPeer(FrameworkElement owner, Func<string> text) : base(owner)
        {
            this.text = text;
        }

        protected override string GetNameCore()
        {
            return this.text() ?? string.Empty;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Text;
        }

        protected override bool IsControlElementCore()
        {
            return true;
        }

        protected override bool IsContentElementCore()
        {
            return true;
        }
    }
}
