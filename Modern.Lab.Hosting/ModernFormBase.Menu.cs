using System.Windows.Forms;

using Modern.Lab.Hosting.Menus;

namespace Modern.Lab.Hosting
{
    /// <summary>메뉴 패널 연결 — <see cref="MenuPanelShortcut"/> 를 누르면 <see cref="ModernMenuPanelForm"/> 을 셸 창 왼쪽에 열고, 열려 있으면 닫는다(2026-11-26).
    /// 키는 테마 창(<c>ModernFormBase.Theme.cs</c>)과 같은 두 길로 받는다: ① 폼의 <c>ProcessCmdKey</c>, ② 프로세스 전체 메시지 필터(포커스가 셸의
    /// 다른 컨트롤에 있거나 아무 컨트롤에도 없을 때). 필터는 첫 모던 폼이 만들어질 때 한 번 등록된다 — 모던 화면을 열기 전부터 키가 먹어야 하는
    /// 셸은 시작할 때 <see cref="InstallMenuPanelShortcut"/> 를 한 번 부른다. 모달 창이 떠 있을 때는 열지 않는다.
    /// 이 파일을 함께 컴파일하지 않는 프로젝트(갤러리)에서는 단축키가 없다.</summary>
    public partial class ModernFormBase
    {
        private static bool menuShortcutFilterInstalled;

        /// <summary>메뉴 패널 단축키를 프로세스 전체에 건다 — 두 번째 호출부터는 아무 일도 없다.</summary>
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

        // WM_KEYDOWN / WM_SYSKEYDOWN 에서 단축키를 잡는다 — 포커스가 어디에 있든 메시지 루프를 지나는 키는 모두 본다.
        private sealed class MenuShortcutFilter : IMessageFilter
        {
            private const int WmKeyDown = 0x0100;
            private const int WmSysKeyDown = 0x0104;
            private const long PreviousKeyDown = 0x40000000L;

            public bool PreFilterMessage(ref Message m)
            {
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
        }
    }
}
