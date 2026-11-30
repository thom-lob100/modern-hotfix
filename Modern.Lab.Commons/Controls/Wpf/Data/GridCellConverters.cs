using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Modern.Lab.Controls.Wpf.Common;

namespace Modern.Lab.Controls.Wpf.Data
{
    // ===== ModernDataGridControl의 배지/버튼 셀이 쓰는 값 변환기 모음 =====
    // (GridColumnFactory가 생성하는 CellTemplate 바인딩 전용 — 외부 공개 아님.)

    /// <summary>색 문자열("#FEE2E2") → 배경 브러시. 해석 불가면 투명(일반 텍스트처럼 보임).</summary>
    internal sealed class BadgeBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Color color;

            if (ChipColorHelper.TryParseColor(value == null ? null : value.ToString(), out color))
            {
                SolidColorBrush brush = new SolidColorBrush(color);
                brush.Freeze();
                return brush;
            }

            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 색 문자열 → 배경에서 유도한 글자색 브러시. 해석 불가거나 완전 투명(#00RRGGBB — 글자만 보이는 배지)이면 기본 글자색 상속 —
    /// 셀 글자색을 따르므로 고른 줄에서는 선택 글자색이 된다(2026-12-01, 전에는 투명 색의 바탕에서 유도해 선택색 위에서 읽히지 않았다).
    /// </summary>
    internal sealed class BadgeForegroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Color color;

            if (ChipColorHelper.TryParseColor(value == null ? null : value.ToString(), out color) && color.A > 0)
            {
                SolidColorBrush brush = new SolidColorBrush(ChipColorHelper.DeriveForeground(color));
                brush.Freeze();
                return brush;
            }

            return DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 배지 글자색 — 색 경로의 변환기(inner)가 글자색을 내면 그 색이고, 내지 않으면(글자만 보이는 배지 — 색 없음 · 완전 투명 · 판정 값 빈 값)
    /// 배지를 담은 내용 표시기(ContentPresenter)가 물려받은 글자색이다. 그리드 셀에서는 셀 글자색이라 고른 줄에서는 선택 글자색이 되고,
    /// 병합 스팬에서는 스팬이 정한 색(띠 안쪽 겹은 선택 글자색)이다(2026-12-01). 바인딩 변환기가 UnsetValue 를 내면 글자색이 물려받은 값이 아니라
    /// 기본값(검정)이 되어, 어두운 테마와 선택색 위에서 읽히지 않았다. values[0] = 색 경로 값, values[1] = 담은 쪽 글자색.
    /// </summary>
    internal sealed class BadgeTextForegroundConverter : IMultiValueConverter
    {
        private readonly IValueConverter inner;

        internal BadgeTextForegroundConverter(IValueConverter inner)
        {
            this.inner = inner;
        }

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // 색 경로의 바인딩이 값을 못 가져왔으면(칸 · 속성이 데이터에 없음) 안쪽 변환기에 넘기지 않는다 — UnsetValue 를 글자로 읽어
            // 배경 없이 글자에만 팔레트색이 붙었다(2026-12-01, 코덱스 8cca7740 검토).
            object own = values == null || values.Length == 0 || this.inner == null || values[0] == DependencyProperty.UnsetValue
                    ? DependencyProperty.UnsetValue
                    : this.inner.Convert(values[0], targetType, parameter, culture);

            return HolderFallback(own, values, 1);
        }

        // 변환 결과가 브러시가 아니면 담은 쪽 글자색(values[index])으로 돌린다 — 그것도 없으면 UnsetValue.
        internal static object HolderFallback(object own, object[] values, int index)
        {
            if (own is Brush)
            {
                return own;
            }

            return values != null && values.Length > index && values[index] is Brush ? values[index] : DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 콤보 셀 배지 표시용 — 선택 값(항목 문자열) → 항목별 지정 색 브러시.
    /// GridColumnFactory가 컬럼의 (ComboItems, ComboItemColors) 쌍으로 만들어
    /// 배경(foreground=false)과 글자색(foreground=true) 두 인스턴스를 쓴다.
    /// 목록에 없는 값(미선택 포함)은 UnsetValue — 바인딩의 FallbackValue나
    /// 기본값(배경 없음 / 글자색 상속)으로 떨어진다.
    /// </summary>
    internal sealed class ComboItemBadgeConverter : IValueConverter
    {
        private readonly System.Collections.Generic.Dictionary<string, Brush> brushes;

        internal ComboItemBadgeConverter(string[] items, string[] colors, bool foreground)
        {
            this.brushes = new System.Collections.Generic.Dictionary<string, Brush>(
                    StringComparer.OrdinalIgnoreCase);

            int count = items != null && colors != null
                    ? Math.Min(items.Length, colors.Length)
                    : 0;

            for (int index = 0; index < count; index++)
            {
                Color color;

                if (items[index] != null && ChipColorHelper.TryParseColor(colors[index], out color))
                {
                    SolidColorBrush brush = new SolidColorBrush(
                            foreground ? ChipColorHelper.DeriveForeground(color) : color);
                    brush.Freeze();
                    this.brushes[items[index]] = brush;
                }
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Brush brush;

            if (value != null && this.brushes.TryGetValue(value.ToString(), out brush))
            {
                return brush;
            }

            return DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 콤보 드롭다운 항목의 선택 체크(✓) 표시용 — ComboBoxItem.IsSelected가
    /// 참이면 Visible, 거짓이면 **Hidden**(자리를 유지해 항목 간 글자 시작점이
    /// 정렬된다). 필드(선택 값 표시 영역)에는 ComboBoxItem 조상이 없어 바인딩이
    /// 실패하는데, 그때는 바인딩의 FallbackValue(Collapsed)로 떨어져 체크
    /// 자리 자체가 사라진다.
    /// </summary>
    internal sealed class SelectedToCheckVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool && (bool)value ? Visibility.Visible : Visibility.Hidden;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>배지 유도색의 출처 — BadgeDerivedColorConverter가 값에서 색을 만드는 규칙.</summary>
    internal enum BadgeColorSource
    {
        /// <summary>셀 값 자체 → Palette.FromValue (같은 값 = 항상 같은 색).</summary>
        Auto,

        /// <summary>그룹 키 → 정수면 Palette 인덱스, 문자열이면 FromValue.</summary>
        Group,

        /// <summary>의미 어휘 → SemanticColors.FromName.</summary>
        Semantic
    }

    /// <summary>
    /// 값에서 유도한 배지 색 변환기 — BadgeAutoColor/BadgeGroupMember/
    /// BadgeSemanticMember 셀이 쓴다. 색 문자열이 아니라 **판정 값**을 받아
    /// 현재 테마의 색으로 바꾼다는 점이 BadgeBackground/ForegroundConverter와
    /// 다르다. 빈 값/null은 색 없음(배경 투명·글자색 상속)이다.
    /// </summary>
    internal sealed class BadgeDerivedColorConverter : IValueConverter
    {
        private readonly BadgeColorSource source;
        private readonly bool foreground;

        internal BadgeDerivedColorConverter(BadgeColorSource source, bool foreground)
        {
            this.source = source;
            this.foreground = foreground;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string hex = this.Resolve(value);
            Color color;

            if (hex != null && ChipColorHelper.TryParseColor(hex, out color))
            {
                SolidColorBrush brush = new SolidColorBrush(
                        this.foreground ? ChipColorHelper.DeriveForeground(color) : color);
                brush.Freeze();
                return brush;
            }

            return this.foreground ? DependencyProperty.UnsetValue : (object)Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        // 판정 값 → 색 문자열. 빈 값은 null(색 없음).
        private string Resolve(object value)
        {
            string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();

            if (Modern.Lab.Theming.Palette.NormalizeValue(text).Length == 0)
            {
                return null;
            }

            switch (this.source)
            {
                case BadgeColorSource.Group:
                    // 정수 = Palette 인덱스, 문자열 키 = FromValue (트리 배지와 공통 규칙).
                    return ChipColorHelper.GroupColorText(text);
                case BadgeColorSource.Semantic:
                    return Modern.Lab.Theming.SemanticColors.FromName(text);
                default:
                    return Modern.Lab.Theming.Palette.FromValue(text);
            }
        }
    }

    /// <summary>버튼 유도색의 부위 — ButtonDerivedColorConverter가 캡션 값에서 만드는 상태별 색.</summary>
    internal enum ButtonColorPart
    {
        /// <summary>평상시 배경 — 테마 표면 그대로 (중립 Secondary 버튼과 같은 깨끗한 면).</summary>
        Background,

        /// <summary>평상시 글자 — 칩 색 계열의 진한 톤 (대비 4.5:1 보장).</summary>
        Foreground,

        /// <summary>평상시 테두리 — 칩과 글자색의 중간 톤 (색 정체성 담당).</summary>
        Border,

        /// <summary>hover 배경 — 그 값의 배지 칩(파스텔)이 채워진다.</summary>
        HoverBackground,

        /// <summary>hover 글자 — 칩 배경에서 유도 (배지와 같은 규칙).</summary>
        HoverForeground,

        /// <summary>pressed 배경 — 칩을 글자색 쪽으로 한 단계 끌어낸 짙은 칩.</summary>
        PressedBackground,

        /// <summary>pressed 글자 — pressed 배경에 대해 대비를 다시 보장.</summary>
        PressedForeground,

        /// <summary>hover/pressed 테두리 — 글자색 그대로 (중립 버튼의 액센트 테두리 자리).</summary>
        EmphasisBorder
    }

    /// <summary>
    /// 캡션 값에서 유도한 버튼 색 변환기 — ButtonAutoColor 셀이 쓴다. 색의
    /// 정체(Hue)는 배지 자동색과 같은 Palette.FromValue 칩에서 오지만, 배경은
    /// **중립 Secondary 버튼과 같은 테마 표면 그대로**다 — 칩 전면 채움은 버튼
    /// 면적에서 너무 강렬했고(2026-08-12 지적), 표면 틴트는 흰색도 색도 아닌
    /// 애매한 면이 됐다(2026-08-13 지적). 색 구분은 **글자와 테두리**가 쥐고,
    /// hover에서만 그 값의 배지 칩(파스텔)이 채워져 배지와 같은 색 계열로
    /// 읽힌다. pressed는 칩을 한 단계 짙게. 글자는 각 단계 배경에 대해 대비
    /// 4.5:1을 다시 보장한다. 빈 캡션/해석 불가 값은 중립 버튼 브러시로 폴백.
    /// </summary>
    internal sealed class ButtonDerivedColorConverter : IValueConverter
    {
        // 테두리 = 칩을 글자색 쪽으로 — 흰 면 위에서 색 정체성을 쥐는 중간 톤.
        private const double BorderBlend = 0.45;

        // pressed = 칩을 글자색 쪽으로 살짝 — hover(칩)보다 한 단계 짙다.
        private const double PressedBlend = 0.12;

        private readonly ButtonColorPart part;
        private readonly Brush fallback;

        internal ButtonDerivedColorConverter(ButtonColorPart part, Brush fallback)
        {
            this.part = part;
            this.fallback = fallback;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();

            return Resolve(text, this.part, this.fallback);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        /// <summary>캡션 → 부위별 색 브러시. 고정 캡션 컬럼은 스타일 생성 시 한 번만 부른다.</summary>
        internal static Brush Resolve(string text, ButtonColorPart part, Brush fallback)
        {
            Color chip;

            if (Modern.Lab.Theming.Palette.NormalizeValue(text ?? string.Empty).Length == 0
                || !ChipColorHelper.TryParseColor(Modern.Lab.Theming.Palette.FromValue(text), out chip))
            {
                return fallback;
            }

            // 테마 표면(GDI+ 미러 토큰)을 WPF 색으로 — 평상시 배경이 된다.
            System.Drawing.Color surfaceToken = Modern.Lab.Theming.ModernTheme.Surface;
            Color surface = Color.FromRgb(surfaceToken.R, surfaceToken.G, surfaceToken.B);

            // 글자색은 칩에서 유도해 Hue 정체성을 지킨다 — 흰 표면에서는 그대로
            // 통과하고, 안 나오는 테마에서만 그 배경 기준으로 재유도한다.
            Color foreground = ChipColorHelper.DeriveForeground(chip);
            Color result;

            switch (part)
            {
                case ButtonColorPart.Foreground:
                    result = EnsureReadableOn(foreground, surface);
                    break;
                case ButtonColorPart.Border:
                    result = ChipColorHelper.Blend(chip, foreground, BorderBlend);
                    break;
                case ButtonColorPart.HoverBackground:
                    result = chip;
                    break;
                case ButtonColorPart.HoverForeground:
                    // 칩 배경 위 글자 — 배지와 같은 유도 규칙이라 대비가 보장된다.
                    result = foreground;
                    break;
                case ButtonColorPart.PressedBackground:
                    result = ChipColorHelper.Blend(chip, foreground, PressedBlend);
                    break;
                case ButtonColorPart.PressedForeground:
                    result = EnsureReadableOn(
                            foreground, ChipColorHelper.Blend(chip, foreground, PressedBlend));
                    break;
                case ButtonColorPart.EmphasisBorder:
                    result = foreground;
                    break;
                default:
                    result = surface;
                    break;
            }

            SolidColorBrush brush = new SolidColorBrush(result);
            brush.Freeze();

            return brush;
        }

        // 원하는 글자색이 그 배경에서 4.5:1이 안 나오면 배경 기준으로 재유도한다
        // (재유도는 흑/백 강등까지 포함하므로 결과는 항상 4.5:1 이상이다).
        private static Color EnsureReadableOn(Color preferred, Color background)
        {
            if (ChipColorHelper.WcagContrast(preferred, background) >= 4.5)
            {
                return preferred;
            }

            return ChipColorHelper.DeriveForeground(background);
        }
    }

    /// <summary>
    /// 배지 강조(BadgeAccentValues) — 셀 값이 선언한 목록에 있으면 배지를
    /// 진한 오류 채움(ModernTheme.ErrorFill)으로 바꾸고, 아니면 평소 색
    /// 규칙(안쪽 컨버터)에 맡긴다.
    ///
    /// **진한 채움을 쓰는 이유**: 주변 배지가 전부 옅은 파스텔이라 같은 톤의 빨강을
    /// 더해도 눈에 걸리지 않는다. 채도와 무게가 다른 칩이라야 종류가 다른 신호로
    /// 읽힌다. 글자색은 채움색에서 유도하므로 전 테마에서 대비가 보장된다
    /// (최저 4.63 — 컨트롤 계약 검사가 지킨다).
    ///
    /// 값 0 = 색 경로가 주는 값(평소 색), 값 1 = 셀 값(강조 판정), 글자색이면 값 2 = 담은 쪽 글자색 —
    /// 강조 값이 아닌 행이 색을 못 내면(글자만 보이는 배지 · 색 경로 바인딩 실패) 그 색을 쓴다(2026-12-01, 코덱스 8cca7740 검토).
    /// </summary>
    internal sealed class BadgeAccentColorConverter : IMultiValueConverter
    {
        private readonly System.Collections.Generic.HashSet<string> values;

        private readonly IValueConverter inner;

        private readonly bool foreground;

        internal BadgeAccentColorConverter(
                string accentValues, IValueConverter inner, bool foreground)
        {
            this.inner = inner;
            this.foreground = foreground;
            this.values = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

            foreach (string part in (accentValues ?? string.Empty).Split(new char[] { ';', ',' }))
            {
                string normalized = Modern.Lab.Theming.Palette.NormalizeValue(part);

                if (normalized.Length > 0)
                {
                    this.values.Add(normalized);
                }
            }
        }

        public object Convert(
                object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            object cell = values != null && values.Length > 1 ? values[1] : null;

            if (this.IsAccent(cell))
            {
                System.Drawing.Color fill = Modern.Lab.Theming.ModernTheme.ErrorFill;
                Color chip = Color.FromRgb(fill.R, fill.G, fill.B);
                SolidColorBrush brush = new SolidColorBrush(
                        this.foreground ? ChipColorHelper.DeriveForeground(chip) : chip);
                brush.Freeze();

                return brush;
            }

            if (this.inner == null)
            {
                return this.foreground
                        ? BadgeTextForegroundConverter.HolderFallback(DependencyProperty.UnsetValue, values, 2)
                        : (object)Brushes.Transparent;
            }

            object source = values != null && values.Length > 0 ? values[0] : null;

            // 색 경로의 바인딩이 값을 못 가져왔으면(칸이 데이터에 없음) 안쪽 변환기에 넘기지 않는다 — 배경은 칠하지 않고 글자는 담은 쪽 글자색이다.
            // 배경만 UnsetValue 를 글자로 읽어 중립색으로 칠하면 담은 쪽 글자색과 대비가 맞지 않았다(2026-12-01, 코덱스 7b631ace 검토).
            if (source == DependencyProperty.UnsetValue)
            {
                return this.foreground
                        ? BadgeTextForegroundConverter.HolderFallback(DependencyProperty.UnsetValue, values, 2)
                        : (object)Brushes.Transparent;
            }

            if (this.foreground)
            {
                return BadgeTextForegroundConverter.HolderFallback(
                        this.inner.Convert(source, targetType, parameter, culture), values, 2);
            }

            return this.inner.Convert(source, targetType, parameter, culture);
        }

        /// <summary>셀 값이 강조 목록에 드는지 — 병합 칸이 행마다 채운 배지인지 가를 때도 쓴다.</summary>
        internal bool IsAccent(object cell)
        {
            string text = cell == null || cell == DBNull.Value || cell == DependencyProperty.UnsetValue
                    ? string.Empty
                    : cell.ToString();

            return this.values.Contains(Modern.Lab.Theming.Palette.NormalizeValue(text));
        }

        public object[] ConvertBack(
                object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 배지 강조 테두리 — 셀 값이 목록에 있으면 글자색과 같은 선, 아니면 투명.
    /// 두께는 모든 행에 고정이라 강조 여부로 폭이 흔들리지 않는다.
    /// </summary>
    internal sealed class BadgeAccentOutlineConverter : IValueConverter
    {
        private readonly System.Collections.Generic.HashSet<string> values;

        internal BadgeAccentOutlineConverter(string accentValues)
        {
            this.values = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

            foreach (string part in (accentValues ?? string.Empty).Split(new char[] { ';', ',' }))
            {
                string normalized = Modern.Lab.Theming.Palette.NormalizeValue(part);

                if (normalized.Length > 0)
                {
                    this.values.Add(normalized);
                }
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();

            if (!this.values.Contains(Modern.Lab.Theming.Palette.NormalizeValue(text)))
            {
                return Brushes.Transparent;
            }

            System.Drawing.Color fill = Modern.Lab.Theming.ModernTheme.ErrorFill;
            SolidColorBrush brush = new SolidColorBrush(
                    ChipColorHelper.DeriveForeground(Color.FromRgb(fill.R, fill.G, fill.B)));
            brush.Freeze();

            return brush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 값이 있으면 보이고 비면 숨긴다 — 행마다 캡션이 다른 버튼 컬럼에서
    /// 할 일이 없는 행의 버튼을 지우는 데 쓴다.
    /// </summary>
    internal sealed class TextPresentVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value == null || value == DBNull.Value
                    ? string.Empty
                    : value.ToString().Trim();

            return text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// 배지 값 → 회전 하이라이트 표시 여부 — BadgeSpinValues 선언형 판정.
    /// 셀 값이 선언한 목록(세미콜론/쉼표 구분)에 있으면 Visible.
    /// 비교는 FromValue와 같은 정규화(공백/대소문자 무시)를 쓴다.
    /// </summary>
    internal sealed class SpinValuesVisibilityConverter : IValueConverter
    {
        private readonly System.Collections.Generic.HashSet<string> values;

        internal SpinValuesVisibilityConverter(string spinValues)
        {
            this.values = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

            foreach (string part in (spinValues ?? string.Empty).Split(new char[] { ';', ',' }))
            {
                string normalized = Modern.Lab.Theming.Palette.NormalizeValue(part);

                if (normalized.Length > 0)
                {
                    this.values.Add(normalized);
                }
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value == null || value == DBNull.Value ? string.Empty : value.ToString();

            return this.values.Contains(Modern.Lab.Theming.Palette.NormalizeValue(text))
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>bool 또는 "Y"/"YES"/"TRUE"/"1" 계열 문자열을 참으로 해석한다.</summary>
    internal sealed class TruthyToBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return IsTruthy(value);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        /// <summary>
        /// 참 판정 규칙 그 자체 — 변환기 밖(체크박스 값 어휘, 헤더 전체 선택)에서도
        /// 같은 규칙을 써야 셀과 헤더가 서로 다른 답을 내지 않는다.
        /// </summary>
        internal static bool IsTruthy(object value)
        {
            if (value is bool)
            {
                return (bool)value;
            }

            if (value == null || value == DBNull.Value)
            {
                return false;
            }

            string text = value.ToString().Trim();

            return text.Equals("Y", StringComparison.OrdinalIgnoreCase)
                || text.Equals("YES", StringComparison.OrdinalIgnoreCase)
                || text.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
                || text == "1";
        }
    }

    /// <summary>
    /// 체크박스 셀의 **값 어휘** 변환기 — 값 컬럼이 bool이 아니라 "Y"/"N" 같은
    /// 문자열일 때 쓴다 (<c>CheckTrueValue</c>/<c>CheckFalseValue</c>).
    ///
    /// 읽기: 참 값과 같으면 체크, 거짓 값과 같으면 해제, 둘 다 아니면 일반 참
    /// 규칙(bool·"Y"·"YES"·"TRUE"·"1")으로 떨어뜨린다 — 널/빈 값이 섞인 컬럼도
    /// 예외 없이 해제가 된다.
    ///
    /// 쓰기: 체크 여부를 **원본 어휘 그대로** 되돌린다. 이 변환기가 없으면 토글이
    /// 문자열 컬럼에 bool을 쓰고, DataTable이 그것을 "True"/"False"로 바꿔 담아
    /// 조회가 준 Y/N 어휘가 조용히 오염된다.
    /// </summary>
    internal sealed class GridCheckValueConverter : IValueConverter
    {
        private readonly string trueValue;

        private readonly string falseValue;

        internal GridCheckValueConverter(string trueValue, string falseValue)
        {
            this.trueValue = trueValue;
            this.falseValue = falseValue;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Read(value, this.trueValue, this.falseValue);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is bool && (bool)value ? this.trueValue : this.falseValue;
        }

        /// <summary>어휘 기준 참 판정 — 헤더 전체 선택도 이 규칙으로 읽는다.</summary>
        internal static bool Read(object value, string trueValue, string falseValue)
        {
            string text = value == null || value == DBNull.Value
                    ? string.Empty
                    : value.ToString().Trim();

            if (text.Equals(trueValue, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (text.Equals(falseValue, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return TruthyToBooleanConverter.IsTruthy(value);
        }
    }

    /// <summary>
    /// 텍스트 셀 편집 커밋용 값 변환기. 표시 방향(Convert)은 손대지 않고
    /// (표시 서식은 바인딩의 StringFormat이 담당), 커밋 방향(ConvertBack)에서
    /// 편집기의 표시 문자열을 원본 값으로 되돌린다:
    /// - 숫자 서식 컬럼("N0" 등 Format 지정)은 천단위 콤마가 포함된 표시
    ///   문자열("1,234")을 숫자로 파싱해 되돌린다 — 콤마 낀 문자열을 그대로
    ///   원본에 쓰면 DataTable 타입 변환이 실패한다.
    /// - 빈 입력은 DataTable(object 타깃)에는 DBNull, 그 외에는 null로 쓴다.
    /// - 변환 실패는 UnsetValue를 돌려줘 바인딩 검증 오류(빨간 테두리 +
    ///   커밋 거부)로 이어진다 — 잘못된 값이 원본에 들어가는 일이 없다.
    /// Format이 비어 있으면 문자열을 그대로 넘긴다(문자열 컬럼 값 보존;
    /// 날짜 등 타입 컬럼은 DataTable/바인딩의 기본 변환이 파싱한다).
    /// </summary>
    internal sealed class GridEditValueConverter : IValueConverter
    {
        private readonly string format;

        internal GridEditValueConverter(string format)
        {
            this.format = format ?? string.Empty;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // 문자열로 내려온 날짜/숫자도 Format이 적용되게 타입으로 해석한다
            // (예: java Timestamp 문자열 "2026-07-29 12:00:00.0" + "yyyy-MM-dd HH:mm").
            // 해석 실패/Format 없음이면 원본 그대로 — StringFormat이 알아서 처리.
            return GridAutoFitMeasurer.CoerceForFormat(value, this.format);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = value == null ? string.Empty : value.ToString().Trim();
            Type target = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (text.Length == 0)
            {
                // 빈 입력 — DataRowView 인덱서(object 타깃)는 null을 거부하므로
                // DBNull로 쓴다. 값 타입 타깃의 null은 바인딩이 거부해 검증
                // 오류가 된다(비울 수 없는 컬럼).
                if (target == typeof(object))
                {
                    return DBNull.Value;
                }

                if (target == typeof(string))
                {
                    return string.Empty;
                }

                return null;
            }

            // 숫자 서식 컬럼: 표시 문자열의 콤마/소수점을 문화권 규칙으로 파싱한다.
            if (this.format.Length > 0)
            {
                decimal number;

                if (decimal.TryParse(text, NumberStyles.Number, culture, out number))
                {
                    if (target == typeof(object))
                    {
                        // DataTable이 컬럼 타입(int/decimal/...)으로 마저 변환한다.
                        return number;
                    }

                    try
                    {
                        return System.Convert.ChangeType(number, target, culture);
                    }
                    catch (Exception)
                    {
                        return DependencyProperty.UnsetValue;
                    }
                }
            }

            if (target == typeof(object) || target == typeof(string))
            {
                return text;
            }

            // 타입 컬럼(POCO 속성 등)은 문자열을 대상 타입으로 직접 변환한다.
            if (target == typeof(DateTime))
            {
                DateTime parsed;

                if (DateTime.TryParse(text, culture, DateTimeStyles.None, out parsed))
                {
                    return parsed;
                }

                return DependencyProperty.UnsetValue;
            }

            try
            {
                return System.Convert.ChangeType(text, target, culture);
            }
            catch (Exception)
            {
                return DependencyProperty.UnsetValue;
            }
        }
    }

    /// <summary>
    /// 참 계열 값(bool/Y/YES/TRUE/1)을 Visible로, 그 외를 Collapsed로 바꾼다 —
    /// 스피너 컬럼이 행별 활성 여부에 따라 셀 내용을 보이거나 숨길 때 쓴다.
    /// </summary>
    internal sealed class TruthyToVisibilityConverter : IValueConverter
    {
        private static readonly TruthyToBooleanConverter truthy = new TruthyToBooleanConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool on = (bool)truthy.Convert(value, typeof(bool), parameter, culture);
            return on ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
