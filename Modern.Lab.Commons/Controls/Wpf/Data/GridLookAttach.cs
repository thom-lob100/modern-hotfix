using System.Windows;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 목록 모양(<see cref="GridLook.List"/>)이 칸마다 붙이는 표시(2026-12-04) — 그리드가 칸 정의의 <c>LeftLine</c> 을 칸(DataGridColumn)에
    /// 옮겨 두면, 목록 모양의 머리글 · 셀 템플릿이 이 값으로 칸 왼쪽 세로선을 켠다.
    /// </summary>
    public static class GridLookAttach
    {
        /// <summary>칸의 왼쪽 끝에 세로선을 긋는지.</summary>
        public static readonly DependencyProperty LeftLineProperty =
            DependencyProperty.RegisterAttached(
                "LeftLine",
                typeof(bool),
                typeof(GridLookAttach),
                new PropertyMetadata(false));

        /// <summary>
        /// 칸 내용의 왼쪽 들임 — 왼쪽 세로선의 두께와, 비율 폭 칸의 경계를 정수 픽셀로 내림하면서 생긴 반 픽셀 이상의 차이(1px)를 더한 값.
        /// 그리드가 칸 폭을 셈할 때 넣는다(<c>ApplyFillWidths</c>).
        /// </summary>
        public static readonly DependencyProperty ContentInsetProperty =
            DependencyProperty.RegisterAttached(
                "ContentInset",
                typeof(Thickness),
                typeof(GridLookAttach),
                new PropertyMetadata(new Thickness(0d)));

        public static Thickness GetContentInset(DependencyObject element)
        {
            return (Thickness)element.GetValue(ContentInsetProperty);
        }

        public static void SetContentInset(DependencyObject element, Thickness value)
        {
            element.SetValue(ContentInsetProperty, value);
        }

        public static bool GetLeftLine(DependencyObject element)
        {
            return (bool)element.GetValue(LeftLineProperty);
        }

        public static void SetLeftLine(DependencyObject element, bool value)
        {
            element.SetValue(LeftLineProperty, value);
        }
    }
}
