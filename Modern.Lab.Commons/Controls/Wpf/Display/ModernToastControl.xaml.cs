using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Modern.Lab.Controls.Wpf.Display
{
    /// <summary>
    /// 자동 소멸 알림(토스트)의 내용 카드 — 종류별 색 아이콘 + 메시지.
    /// Error/Warning에는 복사 버튼, Error에는 닫기 버튼이 함께 보인다
    /// (2026-08-23 현장 보고: 실패 사유를 읽기 전에 사라지고 전달 수단이 없었다).
    /// 표시/숨김/위치/수명은 래퍼(ModernToast)가 담당하고, 이 컨트롤은 내용만 그린다 —
    /// 클립보드 접근도 래퍼가 수행한다(버튼은 CopyRequested/CloseRequested만 올린다).
    /// </summary>
    public partial class ModernToastControl : UserControl
    {
        /// <summary>알림 메시지.</summary>
        public static readonly DependencyProperty MessageProperty =
            DependencyProperty.Register(
                "Message",
                typeof(string),
                typeof(ModernToastControl),
                new PropertyMetadata(string.Empty));

        /// <summary>알림 종류 (아이콘·색·동작 버튼 노출 결정).</summary>
        public static readonly DependencyProperty KindProperty =
            DependencyProperty.Register(
                "Kind",
                typeof(ToastKind),
                typeof(ModernToastControl),
                new PropertyMetadata(ToastKind.Info, OnKindChanged));

        /// <summary>오류 아이콘의 그림 — <see cref="Kind"/> 가 <see cref="ToastKind.Error"/> 일 때만 쓰인다.</summary>
        public static readonly DependencyProperty SymbolProperty =
            DependencyProperty.Register(
                "Symbol",
                typeof(ModernMessageSymbol),
                typeof(ModernToastControl),
                new PropertyMetadata(ModernMessageSymbol.Default, OnSymbolChanged));

        // 복사 확인(체크) 표시가 원래 아이콘으로 돌아오기까지의 시간.
        private static readonly TimeSpan copyConfirmationHold = TimeSpan.FromMilliseconds(1200);

        private const string CopyGlyphText = "";
        private const string CopiedGlyphText = "";

        private DispatcherTimer copyConfirmationTimer;

        /// <summary>복사 버튼 클릭 — 클립보드 접근은 호스트(래퍼)가 수행한다.</summary>
        internal event EventHandler CopyRequested;

        /// <summary>닫기 버튼 클릭.</summary>
        internal event EventHandler CloseRequested;

        public ModernToastControl()
        {
            this.InitializeComponent();
            this.UpdateActionVisibility();
            this.ApplyIcon();
        }

        /// <summary>알림 메시지.</summary>
        public string Message
        {
            get { return (string)this.GetValue(MessageProperty); }
            set { this.SetValue(MessageProperty, value); }
        }

        /// <summary>알림 종류.</summary>
        public ToastKind Kind
        {
            get { return (ToastKind)this.GetValue(KindProperty); }
            set { this.SetValue(KindProperty, value); }
        }

        /// <summary>오류 아이콘의 그림 (오류 종류에서만 쓰인다).</summary>
        public ModernMessageSymbol Symbol
        {
            get { return (ModernMessageSymbol)this.GetValue(SymbolProperty); }
            set { this.SetValue(SymbolProperty, value); }
        }

        /// <summary>
        /// 복사 성공 피드백 — 아이콘을 잠깐 체크로 바꾼다. 토스트로 알리면 정작
        /// 복사하려던 알림이 덮이므로 반드시 인플레이스 방식이어야 한다.
        /// </summary>
        internal void ShowCopyConfirmation()
        {
            this.CopyGlyph.Text = CopiedGlyphText;

            if (this.copyConfirmationTimer == null)
            {
                this.copyConfirmationTimer = new DispatcherTimer();
                this.copyConfirmationTimer.Interval = copyConfirmationHold;
                this.copyConfirmationTimer.Tick += this.OnCopyConfirmationTick;
            }

            this.copyConfirmationTimer.Stop();
            this.copyConfirmationTimer.Start();
        }

        // 종류 변경은 동작 버튼 노출과 짝이다 — 트리거의 비동기 반영에 맡기지 않고
        // 콜백에서 동기로 반영한다(셀프테스트가 값 대입 직후 상태를 검사한다).
        private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernToastControl control = (ModernToastControl)d;
            control.UpdateActionVisibility();
            control.ApplyIcon();
        }

        private static void OnSymbolChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ModernToastControl)d).ApplyIcon();
        }

        // 오류 아이콘은 그림과 글꼴 유무를 보고 코드가 고르고(다이얼로그와 같은 규칙), 그 밖의 종류는 XAML 트리거에 맡긴다.
        private void ApplyIcon()
        {
            if (this.IconGlyph == null)
            {
                return;
            }

            if (this.Kind == ToastKind.Error)
            {
                ModernMessageDialogControl.ApplyErrorGlyph(this.IconGlyph, this.Symbol);
            }
            else
            {
                ModernMessageDialogControl.RestoreKindGlyph(this.IconGlyph);
            }
        }

        // Error는 스티키라 닫기가 필수이고, Error/Warning은 문구를 다른 곳에
        // 전달할 일이 많아 복사를 제공한다. Info/Success는 흘려도 되는 알림이라
        // 버튼 없이 가볍게 유지한다.
        private void UpdateActionVisibility()
        {
            ToastKind kind = this.Kind;

            this.CopyButton.Visibility =
                    kind == ToastKind.Error || kind == ToastKind.Warning
                            ? Visibility.Visible
                            : Visibility.Collapsed;
            this.CloseButton.Visibility =
                    kind == ToastKind.Error ? Visibility.Visible : Visibility.Collapsed;

            // 새 표시에 이전 복사 확인(체크) 잔상이 남지 않게 한다.
            this.ResetCopyConfirmation();
        }

        private void OnCopyButtonClick(object sender, RoutedEventArgs e)
        {
            if (this.CopyRequested != null)
            {
                this.CopyRequested(this, EventArgs.Empty);
            }
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            if (this.CloseRequested != null)
            {
                this.CloseRequested(this, EventArgs.Empty);
            }
        }

        private void OnCopyConfirmationTick(object sender, EventArgs e)
        {
            this.ResetCopyConfirmation();
        }

        private void ResetCopyConfirmation()
        {
            if (this.copyConfirmationTimer != null)
            {
                this.copyConfirmationTimer.Stop();
            }

            this.CopyGlyph.Text = CopyGlyphText;
        }
    }
}
