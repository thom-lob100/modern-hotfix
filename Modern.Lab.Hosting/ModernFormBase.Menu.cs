using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

using Modern.Lab.Hosting.Menus;

namespace Modern.Lab.Hosting
{
    /// <summary>메뉴 패널 연결 — <see cref="MenuPanelShortcut"/> 를 누르거나 <see cref="MenuPanelMouseButton"/>(휠 버튼)을 누르면
    /// <see cref="ModernMenuPanelForm"/> 을 셸 창 위에 열고, 열려 있으면 닫는다(2026-11-26).
    /// 키는 테마 창(<c>ModernFormBase.Theme.cs</c>)과 같은 두 길로 받는다: ① 폼의 <c>ProcessCmdKey</c>, ② 메시지 필터(포커스가 셸의
    /// 다른 컨트롤에 있거나 아무 컨트롤에도 없을 때). 휠 버튼은 필터로만 받는다. 필터는 첫 모던 폼이 만들어질 때 그 폼의 UI 스레드에
    /// 한 번 등록된다 — 그 스레드의 메시지만 보므로 다른 UI 스레드의 창에서는 키 · 휠이 먹지 않는다. 모던 화면을 열기 전부터 먹어야 하는
    /// 셸은 시작할 때 <see cref="InstallMenuPanelShortcut"/> 를 한 번 부른다. 모달 창이 떠 있을 때는 열지 않는다.
    /// 이 파일을 함께 컴파일하지 않는 프로젝트(갤러리)에서는 단축키가 없다.</summary>
    public partial class ModernFormBase
    {
        private static bool menuShortcutFilterInstalled;

        /// <summary>메뉴 패널 단축키 · 휠 버튼을 지금 UI 스레드에 건다 — 두 번째 호출부터는 아무 일도 없다.</summary>
        public static void InstallMenuPanelShortcut()
        {
            if (menuShortcutFilterInstalled)
            {
                return;
            }

            menuShortcutFilterInstalled = true;
            Application.AddMessageFilter(new MenuShortcutFilter());
        }

        partial void MenuPanelProcessCmdKey(Keys keyData, ref bool handled)
        {
            Keys shortcut = MenuPanelShortcut;

            if (shortcut != Keys.None && keyData == shortcut && !this.IsDisposed && !this.Modal)
            {
                ModernMenuPanelForm.Toggle(this);
                handled = true;
            }
        }

        partial void MenuPanelShortcutInstall()
        {
            InstallMenuPanelShortcut();
        }

        // WM_KEYDOWN / WM_SYSKEYDOWN 에서 단축키를, WM_MBUTTONDOWN 에서 휠 버튼을 잡는다 — 포커스가 어디에 있든 이 스레드의 메시지 루프를
        // 지나는 입력은 모두 본다.
        private sealed class MenuShortcutFilter : IMessageFilter
        {
            private const int WmKeyDown = 0x0100;
            private const int WmSysKeyDown = 0x0104;
            private const int WmMButtonDown = 0x0207;
            private const int WmMButtonUp = 0x0208;
            private const int WmMButtonDblClk = 0x0209;
            private const long PreviousKeyDown = 0x40000000L;
            private const uint GaRoot = 2;

            // 휠 버튼 누름을 먹었으면 짝이 되는 뗌도 먹는다 — 아래 창이 뗌만 받는 일이 없게.
            private bool swallowMiddleUp;

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg == WmMButtonDown || m.Msg == WmMButtonDblClk)
                {
                    return this.OnMiddleDown(m.HWnd);
                }

                if (m.Msg == WmMButtonUp && this.swallowMiddleUp)
                {
                    this.swallowMiddleUp = false;
                    return true;
                }

                if (m.Msg != WmKeyDown && m.Msg != WmSysKeyDown)
                {
                    return false;
                }

                Keys shortcut = MenuPanelShortcut;

                if (shortcut == Keys.None)
                {
                    return false;
                }

                Keys pressed = ((Keys)(int)(long)m.WParam & Keys.KeyCode) | Control.ModifierKeys;

                if (pressed != shortcut)
                {
                    return false;
                }

                Form active = Form.ActiveForm;

                if (active != null && active.Modal)
                {
                    return false;
                }

                // 누르고 있는 동안의 반복 키(이전 키 상태 비트 30)는 먹기만 한다 — 한 번 누르면 한 번만 열고 닫는다.
                if (((long)m.LParam & PreviousKeyDown) != 0)
                {
                    return true;
                }

                ModernMenuPanelForm.Toggle(active != null && !active.IsDisposed ? active : null);
                return true;
            }

            // 휠 버튼은 마우스 아래 창으로 간다 — 그 창의 최상위 창을 기준으로 판단한다. 다른 끌기(마우스 캡처) 중이거나, 그 창이
            // 꺼져 있거나(모달 창이 떠 있으면 주인 창들은 꺼진다) 모달 창이면 먹지 않고 원래 동작으로 넘긴다.
            private bool OnMiddleDown(IntPtr target)
            {
                // 지난 누름의 뗌이 다른 프로그램 창에서 끝났을 수 있다 — 새 누름마다 지우고, 이 누름을 먹을 때만 다시 건다.
                this.swallowMiddleUp = false;

                if (MenuPanelMouseButton != MouseButtons.Middle || target == IntPtr.Zero || GetCapture() != IntPtr.Zero)
                {
                    return false;
                }

                IntPtr root = GetAncestor(target, GaRoot);

                if (root == IntPtr.Zero || !IsWindowEnabled(root))
                {
                    return false;
                }

                Form rootForm = Control.FromHandle(root) as Form;
                Form active = Form.ActiveForm;

                if ((rootForm != null && rootForm.Modal) || (active != null && active.Modal))
                {
                    return false;
                }

                ModernMenuPanelForm.Toggle(new RootWindow(root));
                this.swallowMiddleUp = true;
                return true;
            }

            [DllImport("user32.dll")]
            private static extern IntPtr GetCapture();

            [DllImport("user32.dll")]
            private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool IsWindowEnabled(IntPtr hWnd);

            // 휠 버튼을 누른 최상위 창 — 패널이 그 창 위에 열린다.
            private sealed class RootWindow : IWin32Window
            {
                public RootWindow(IntPtr handle)
                {
                    this.Handle = handle;
                }

                public IntPtr Handle { get; private set; }
            }
        }
    }
}
