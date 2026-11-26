using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

using Modern.Lab.Hosting.ResponseContracts;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;

namespace Modern.Lab.Hosting.Menus
{
    /// <summary>
    /// 메뉴 패널 — 서버가 준 메뉴 목록(<see cref="MenuEntity"/>)을 트리로 보이고, 노드를 더블클릭하거나 Enter 를 누르면 그 화면을 연다(2026-11-26).
    /// 모든 모던 폼에서 <see cref="ModernFormBase.MenuPanelShortcut"/>(기본 Ctrl+Shift+M)로 열고 닫으며, 회사 셸 메뉴에서는 <see cref="Toggle"/> 을 부른다.
    ///
    /// 패널은 지금 활성 창(셸)의 보이는 왼쪽 가장자리에 그 창 높이로 붙는 테두리 없는 창이다. Esc · 바깥 클릭 · 화면을 연 뒤에 닫히고,
    /// 패널 위에 모달 창(오류 창 · 테마 창)이 떠 있는 동안은 닫히지 않는다.
    /// 메뉴 목록은 처음 열 때 한 번 조회하고 프로세스가 끝날 때까지 다시 쓴다 — 응답 칸이 빠졌으면 조회 실패 창을 띄우고 다시 쓰지 않는다.
    /// 같은 부모 아래 순서는 정렬 칸(<c>SORT_NO</c>)이고, 숫자 값이 먼저 숫자 순서로, 그다음 숫자가 아닌 값이 글자 순서로 오며 같으면 응답 순서다.
    /// 폼 이름이 빈 줄은 폴더 글리프, 있으면 화면 글리프가 붙는다.
    ///
    /// 화면을 띄우는 방식은 <see cref="ProgramOpener"/> 가 정한다 — 비어 있으면 같은 형식의 열린 최상위 창을 앞으로 올리고, 없으면
    /// 새로 만들어 최상위 창으로 띄운다. 셸 안에 화면을 넣는 회사 셸은 <c>ModernFormBase.Host.cs</c> 의 <c>AdaptToHost()</c> 에서 처리기를 한 번 넣는다.
    /// </summary>
    public partial class ModernMenuPanelForm : ModernFormBase
    {
        private const string LoadChannel = "menu";
        private const string IconColumn = "MenuPanelIcon";
        private const string FolderIcon = "F12B";
        private const string ScreenIcon = "E7C3";
        private const string OpenFailedCaption = "Menu";
        private const string OpenFailedWhy = "The screen could not be opened.";
        private const string OpenFailedNext = "Copy the details and send them to the developer.";
        private const string MissingColumnsNext =
                "Close the menu and open it again. If it keeps happening, copy the details and send them to support.";

        private static ModernMenuPanelForm openPanel;
        private static DataTable cachedMenus;

        private bool messageShowing;

        public ModernMenuPanelForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.ConfigureTree();
        }

        /// <summary>
        /// 셸이 화면을 여는 자리 — 패널이 고른 메뉴(<see cref="ModernMenuProgram"/>)를 받아 셸 안에 띄운다. 비어 있으면 최상위 창으로 띄운다.
        /// 처리기가 던진 예외는 패널이 오류 창으로 보인다(상세에 메뉴 · 폼 · 파일과 원인).
        /// </summary>
        public static Action<ModernMenuProgram> ProgramOpener { get; set; }

        /// <summary>패널이 열려 있으면 닫고, 아니면 <paramref name="owner"/> 의 최상위 창 왼쪽에 연다.</summary>
        public static void Toggle(IWin32Window owner)
        {
            if (openPanel != null && !openPanel.IsDisposed)
            {
                openPanel.Close();
                return;
            }

            ShowFor(owner);
        }

        /// <summary>패널을 연다 — 이미 열려 있으면 앞으로 올린다. <paramref name="owner"/> 가 없으면 이 프로세스의 활성 창 옆에 연다.</summary>
        public static void ShowFor(IWin32Window owner)
        {
            if (openPanel != null && !openPanel.IsDisposed)
            {
                openPanel.Activate();
                return;
            }

            WindowHandle frame = RootWindowOf(owner);
            ModernMenuPanelForm panel = new ModernMenuPanelForm();
            openPanel = panel;
            panel.FormClosed += OnPanelClosed;
            panel.PlaceBeside(frame);

            if (frame != null)
            {
                panel.Show(frame);
            }
            else
            {
                panel.Show();
            }
        }

        private static void OnPanelClosed(object sender, FormClosedEventArgs e)
        {
            if (ReferenceEquals(openPanel, sender))
            {
                openPanel = null;
            }
        }

        private void ConfigureTree()
        {
            this.treeMenu.IdMember = Schemas.Menu.MenuId.Name;
            this.treeMenu.ParentIdMember = Schemas.Menu.ParentMenuId.Name;
            this.treeMenu.DisplayMember = Schemas.Menu.MenuNm.Name;
            this.treeMenu.IconMember = IconColumn;
            this.treeMenu.ItemActivate += this.OnMenuActivate;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (IsDesignTime() || this.DesignMode)
            {
                return;
            }

            this.ActiveControl = this.treeMenu;

            if (cachedMenus != null)
            {
                this.treeMenu.DataSource = cachedMenus;
                return;
            }

            this.LoadAsync(LoadChannel, this.GetMenus, this.ApplyMenus);
        }

        // 칸이 빠진 응답은 쓰지도 담아 두지도 않는다 — 다음에 열 때 다시 조회한다. 칸도 행도 없는 응답만 0건이다.
        // 패널에는 새로고침 버튼이 없어 안내의 다음 할 일은 "닫았다 다시 열기"다.
        private void ApplyMenus(DataTable menus)
        {
            string missing = MissingMenuColumns(menus);

            if (missing.Length > 0)
            {
                this.treeMenu.DataSource = null;
                this.ShowErrorMessage(
                        this.QueryFailedCaption,
                        ResponseColumns.MissingWhy,
                        MissingColumnsNext,
                        "Menus — missing column " + missing + " (received: " + ReceivedColumns(menus) + ")");
                return;
            }

            DataTable prepared = PrepareMenus(menus);
            cachedMenus = prepared;
            this.treeMenu.DataSource = prepared;
        }

        private static string MissingMenuColumns(DataTable menus)
        {
            if (menus == null || (menus.Columns.Count == 0 && menus.Rows.Count == 0))
            {
                return string.Empty;
            }

            return ResponseColumns.Missing(
                    menus,
                    Schemas.Menu.MenuId.Name,
                    Schemas.Menu.MenuNm.Name,
                    Schemas.Menu.ParentMenuId.Name,
                    Schemas.Menu.SortNo.Name,
                    Schemas.Menu.FormNm.Name,
                    Schemas.Menu.DllNm.Name);
        }

        private static string ReceivedColumns(DataTable menus)
        {
            List<string> names = new List<string>();

            foreach (DataColumn column in menus.Columns)
            {
                names.Add(column.ColumnName);
            }

            return string.Join(", ", names.ToArray());
        }

        // 정렬 칸 순서로 행을 다시 담고 글리프 칸을 붙인다 — 트리는 행 순서대로 자식을 잇는다. 원본 표는 건드리지 않는다.
        private static DataTable PrepareMenus(DataTable source)
        {
            DataTable prepared = source == null ? new DataTable() : source.Clone();

            if (!prepared.Columns.Contains(IconColumn))
            {
                prepared.Columns.Add(IconColumn, typeof(string));
            }

            if (source == null)
            {
                return prepared;
            }

            List<KeyValuePair<int, DataRow>> rows = new List<KeyValuePair<int, DataRow>>();

            for (int index = 0; index < source.Rows.Count; index++)
            {
                rows.Add(new KeyValuePair<int, DataRow>(index, source.Rows[index]));
            }

            rows.Sort(CompareMenuOrder);

            foreach (KeyValuePair<int, DataRow> entry in rows)
            {
                prepared.ImportRow(entry.Value);
                DataRow copy = prepared.Rows[prepared.Rows.Count - 1];
                copy[IconColumn] = Schemas.Menu.FormNm.Text(entry.Value).Length == 0 ? FolderIcon : ScreenIcon;
            }

            return prepared;
        }

        private static int CompareMenuOrder(KeyValuePair<int, DataRow> left, KeyValuePair<int, DataRow> right)
        {
            string leftSort = Schemas.Menu.SortNo.Text(left.Value);
            string rightSort = Schemas.Menu.SortNo.Text(right.Value);
            decimal leftNumber;
            decimal rightNumber;
            bool leftIsNumber = decimal.TryParse(leftSort, NumberStyles.Number, CultureInfo.InvariantCulture, out leftNumber);
            bool rightIsNumber = decimal.TryParse(rightSort, NumberStyles.Number, CultureInfo.InvariantCulture, out rightNumber);
            int order;

            // 숫자 값 무리가 먼저, 숫자가 아닌 값 무리가 뒤 — 무리마다 한 기준으로 비교해 응답 순서와 상관없이 같은 순서가 나온다.
            if (leftIsNumber && rightIsNumber)
            {
                order = leftNumber.CompareTo(rightNumber);
            }
            else if (leftIsNumber != rightIsNumber)
            {
                order = leftIsNumber ? -1 : 1;
            }
            else
            {
                order = string.CompareOrdinal(leftSort, rightSort);
            }

            return order != 0 ? order : left.Key.CompareTo(right.Key);
        }

        private void OnMenuActivate(object sender, EventArgs e)
        {
            DataRow row = SelectedRow(this.treeMenu.SelectedItem);

            if (row == null)
            {
                return;
            }

            ModernMenuProgram program = ModernMenuProgram.FromRow(row);

            if (!program.HasForm)
            {
                return;
            }

            try
            {
                Action<ModernMenuProgram> opener = ProgramOpener;

                if (opener != null)
                {
                    opener(program);
                }
                else
                {
                    OpenAsWindow(program);
                }
            }
            catch (Exception failure)
            {
                this.ShowErrorMessage(
                        OpenFailedCaption,
                        OpenFailedWhy,
                        OpenFailedNext,
                        program.Describe() + Environment.NewLine + Environment.NewLine + failure);
                return;
            }

            // WPF 이벤트 처리 중에 호스트를 치우지 않도록 닫기는 다음 차례로 미룬다.
            this.BeginInvoke(new MethodInvoker(this.Close));
        }

        private static DataRow SelectedRow(object selected)
        {
            DataRowView view = selected as DataRowView;

            if (view != null)
            {
                return view.Row;
            }

            return selected as DataRow;
        }

        // 기본 열기 — 같은 형식의 열린 최상위 창이 있으면 앞으로 올리고, 없으면 새로 만들어 띄운다.
        private static void OpenAsWindow(ModernMenuProgram program)
        {
            Type formType = program.ResolveFormType();

            foreach (Form open in Application.OpenForms)
            {
                if (open.GetType() != formType || open.IsDisposed || !open.TopLevel)
                {
                    continue;
                }

                if (open.WindowState == FormWindowState.Minimized)
                {
                    open.WindowState = FormWindowState.Normal;
                }

                open.Activate();
                return;
            }

            Form form = program.CreateForm();
            form.Show();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                this.Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // 오류 창이 떠 있는 동안은 패널이 비활성이어도 닫지 않는다 — 창의 주인이 사라지면 안 된다.
        protected override void ShowMessage(
                Modern.Lab.Controls.Wpf.Display.ModernMessageKind kind, string caption, string message)
        {
            this.messageShowing = true;

            try
            {
                base.ShowMessage(kind, caption, message);
            }
            finally
            {
                this.messageShowing = false;
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);

            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke(new MethodInvoker(this.CloseIfInactive));
            }
        }

        // 패널이 주인인 모달 창(테마 창 등)이 떠 있으면 닫지 않는다 — 닫으면 그 창이 함께 사라진다. 다른 화면의 모달 창이면 닫는다.
        private void CloseIfInactive()
        {
            if (this.IsDisposed || this.messageShowing || ReferenceEquals(Form.ActiveForm, this) || this.OwnsActiveModal())
            {
                return;
            }

            this.Close();
        }

        // 활성 모달 창의 주인 사슬(GW_OWNER)에 이 패널이 있는지 — ShowDialog(owner) 가 정한 창 주인을 따라 올라간다.
        private bool OwnsActiveModal()
        {
            Form active = Form.ActiveForm;

            if (active == null || !active.Modal || !active.IsHandleCreated || !this.IsHandleCreated)
            {
                return false;
            }

            IntPtr owner = GetWindow(active.Handle, GwOwner);

            while (owner != IntPtr.Zero)
            {
                if (owner == this.Handle)
                {
                    return true;
                }

                owner = GetWindow(owner, GwOwner);
            }

            return false;
        }

        // 패널은 이미 작업 영역 안에 자리를 잡는다 — 베이스의 작업 영역 맞춤이 높이를 다시 줄이지 않게 끈다.
        protected override bool FitToWorkingArea
        {
            get { return false; }
        }

        // 오른쪽 가장자리 한 줄 — 셸 바탕과 패널을 가른다.
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using (Pen pen = new Pen(ModernTheme.Border))
            {
                int x = this.ClientSize.Width - 1;
                e.Graphics.DrawLine(pen, x, 0, x, this.ClientSize.Height);
            }
        }

        // 셸 창의 보이는 왼쪽 가장자리에 그 창 높이로 붙는다 — 작업 영역 밖으로 나가지 않는다. 창을 모르면 커서가 있는 화면의 왼쪽이다.
        private void PlaceBeside(WindowHandle frame)
        {
            Rectangle bounds = frame != null ? VisibleBounds(frame.Handle) : Rectangle.Empty;
            Rectangle area = bounds.Width > 0 && bounds.Height > 0
                    ? Screen.FromRectangle(bounds).WorkingArea
                    : Screen.FromPoint(Cursor.Position).WorkingArea;
            Rectangle visible = Rectangle.Intersect(bounds, area);

            if (visible.Width <= 0 || visible.Height <= 0)
            {
                visible = area;
            }

            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = new Rectangle(visible.Left, visible.Top, Math.Min(this.Width, visible.Width), visible.Height);
        }

        // 창의 보이는 테두리 — Windows 10 이후 창 사각형(GetWindowRect)에는 양옆 · 아래에 보이지 않는 크기 조절 테두리(약 7px)가 들어 있다.
        // DWM 의 보이는 사각형은 물리 좌표라, 창 사각형과 같은 좌표(이 프로세스의 배율 인식 기준)로 바꾼 뒤 창 사각형 안에 들 때만 쓴다 —
        // 시스템 배율 인식 앱을 배율이 다른 모니터로 옮기거나 배율 인식이 없는 앱이면 두 좌표가 다르다(코덱스 검토 2026-11-26).
        private static Rectangle VisibleBounds(IntPtr handle)
        {
            NativeRect window;

            if (!GetWindowRect(handle, out window))
            {
                return Rectangle.Empty;
            }

            Rectangle bounds = Rectangle.FromLTRB(window.Left, window.Top, window.Right, window.Bottom);
            NativeRect frame;
            int result;

            try
            {
                result = DwmGetWindowAttribute(handle, DwmwaExtendedFrameBounds, out frame, Marshal.SizeOf(typeof(NativeRect)));
            }
            catch (DllNotFoundException)
            {
                return bounds;
            }

            if (result != 0)
            {
                return bounds;
            }

            NativePoint topLeft = new NativePoint(frame.Left, frame.Top);
            NativePoint bottomRight = new NativePoint(frame.Right, frame.Bottom);

            if (!ToLogical(handle, ref topLeft) || !ToLogical(handle, ref bottomRight))
            {
                return bounds;
            }

            Rectangle visible = Rectangle.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);

            return visible.Width > 0 && visible.Height > 0 && bounds.Contains(visible) ? visible : bounds;
        }

        // 물리 좌표 → 창의 논리 좌표. Windows 8.1 이전에는 이 함수가 없다 — 그때는 값을 그대로 두고 위의 포함 검사에 맡긴다.
        private static bool ToLogical(IntPtr handle, ref NativePoint point)
        {
            try
            {
                return PhysicalToLogicalPointForPerMonitorDPI(handle, ref point);
            }
            catch (EntryPointNotFoundException)
            {
                return true;
            }
        }

        // 주인 창의 최상위 창 — 셸 안에 든 자식 폼에서 눌러도 셸 창 옆에 붙는다. 주인이 없으면 이 프로세스의 전면 창.
        private static WindowHandle RootWindowOf(IWin32Window owner)
        {
            IntPtr handle = owner != null ? owner.Handle : GetForegroundWindow();

            if (handle == IntPtr.Zero)
            {
                return null;
            }

            IntPtr root = GetAncestor(handle, GaRoot);

            if (root == IntPtr.Zero)
            {
                root = handle;
            }

            uint processId;
            GetWindowThreadProcessId(root, out processId);
            int currentId;

            using (System.Diagnostics.Process current = System.Diagnostics.Process.GetCurrentProcess())
            {
                currentId = current.Id;
            }

            if (processId != (uint)currentId)
            {
                return null;
            }

            return new WindowHandle(root);
        }

        private const uint GaRoot = 2;

        private const int DwmwaExtendedFrameBounds = 9;

        private const uint GwOwner = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;

            public NativePoint(int x, int y)
            {
                this.X = x;
                this.Y = y;
            }
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PhysicalToLogicalPointForPerMonitorDPI(IntPtr hWnd, ref NativePoint point);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out NativeRect value, int size);

        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        // Show(owner) 에 넘기는 창 핸들 — 셸 창이 WinForms 폼이 아니어도 패널이 그 창에 딸린다.
        private sealed class WindowHandle : IWin32Window
        {
            public WindowHandle(IntPtr handle)
            {
                this.Handle = handle;
            }

            public IntPtr Handle { get; private set; }
        }
    }
}
