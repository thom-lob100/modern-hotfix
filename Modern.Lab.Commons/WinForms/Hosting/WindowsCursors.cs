using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Modern.Lab.WinForms.Controls.Hosting
{
    /// <summary>
    /// Windows 에 설정된 커서(테마 · 크기)를 그대로 쓰는 커서. .NET Framework 의 WinForms 는 <see cref="Cursors.Hand"/> ·
    /// <see cref="Cursors.VSplit"/> · <see cref="Cursors.HSplit"/> 를 Windows 에서 받지 않고 어셈블리에 든 32px 흑백 그림으로 만든다 —
    /// 사용자가 커서 테마를 바꾸거나 크기를 키우면 그 그림만 따로 늘어나 어긋난다(2026-11-22, 커서 크기 3배에서 버튼의 손 모양만 커졌다).
    /// 화살표 · 글자 입력 · 대기 · 크기 조절(<see cref="Cursors.SizeWE"/> · <see cref="Cursors.SizeNS"/>)은 WinForms 도 Windows 것을 쓰고
    /// WPF 의 커서는 전부 Windows 것이라, 여기서 바꿔 주는 것은 손 모양 하나다.
    /// </summary>
    public static class WindowsCursors
    {
        private const int HandCursorId = 32649;

        private static readonly bool designerProcess = IsDesignerProcess();
        private static readonly Cursor windowsHand = LoadWindowsCursor(HandCursorId);

        /// <summary>
        /// Windows 의 손 모양(링크 선택) 커서. 디자이너 안에서는 표준 <see cref="Cursors.Hand"/> 를 그대로 돌려준다 — 디자이너는
        /// 표준 목록에 없는 커서를 속성 값으로 보면 Designer.cs 에 적지 못한다. Windows 에서 받지 못했을 때도 표준 값을 돌려준다.
        /// </summary>
        public static Cursor Hand
        {
            get
            {
                if (windowsHand == null || designerProcess || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                {
                    return Cursors.Hand;
                }

                return windowsHand;
            }
        }

        /// <summary>
        /// <paramref name="owner"/>에 걸 손 모양 — 디자이너에 올라간 컨트롤이면 표준 <see cref="Cursors.Hand"/>, 아니면 <see cref="Hand"/>.
        /// 생성자 밖(속성 설정자 · 이벤트 처리)에서 커서를 바꾸는 컨트롤은 이쪽을 쓴다 — 그 시점에는 디자이너가 만드는 중인지
        /// (<see cref="LicenseManager.UsageMode"/>) 알 수 없고 컨트롤이 디자인 화면에 올라가 있는지만 알 수 있다.
        /// </summary>
        public static Cursor HandFor(Control owner)
        {
            return IsInDesigner(owner) ? Cursors.Hand : Hand;
        }

        /// <summary>
        /// 손 모양이면 <paramref name="owner"/>에 맞는 손 모양(<see cref="HandFor"/>)으로 바꿔 돌려준다 — Designer.cs 에 적힌
        /// <c>Cursor = Cursors.Hand</c>(WinForms 내장 그림) 줄을 고치지 않아도 실행 중에는 Windows 손 모양이 나오고, 디자이너
        /// 안에서는 어느 쪽이 들어와도 표준 값으로 남는다. 손 모양이 아닌 커서는 그대로 돌려준다.
        /// </summary>
        public static Cursor Resolve(Control owner, Cursor value)
        {
            if (value == null)
            {
                return value;
            }

            bool hand = value == Cursors.Hand || (windowsHand != null && value == windowsHand);
            return hand ? HandFor(owner) : value;
        }

        private static bool IsInDesigner(Control owner)
        {
            return owner != null && owner.Site != null && owner.Site.DesignMode;
        }

        private static Cursor LoadWindowsCursor(int cursorId)
        {
            try
            {
                // Windows 가 가진 공유 커서라 이 프로세스가 지우지 않는다 — 핸들로 만든 Cursor 는 핸들을 소유하지 않는다.
                IntPtr handle = LoadCursor(IntPtr.Zero, new IntPtr(cursorId));
                return handle == IntPtr.Zero ? null : new Cursor(handle);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsDesignerProcess()
        {
            try
            {
                using (Process process = Process.GetCurrentProcess())
                {
                    return string.Equals(process.ProcessName, "devenv", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);
    }
}
