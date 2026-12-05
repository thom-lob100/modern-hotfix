using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

using Modern.Lab.Hosting.ResponseContracts;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Hosting.Theming;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Hosting.Menus
{
    /// <summary>
    /// 메뉴 패널 — 서버가 준 메뉴 목록(<see cref="MenuEntity"/>)을 원형 메뉴(<c>ModernRadialMenu</c>)로 보이고, 화면 조각을 누르거나
    /// Enter 를 누르면 그 화면을 연다(2026-11-26). 모든 모던 폼에서 <see cref="ModernFormBase.MenuPanelShortcut"/>(기본 Ctrl+Shift+M)와
    /// <see cref="ModernFormBase.MenuPanelMouseButton"/>(기본 휠 버튼)으로 열고 닫으며, 회사 셸 메뉴에서는 <see cref="Toggle"/> 을 부른다.
    ///
    /// 패널은 지금 활성 창(셸)의 보이는 사각형을 그대로 덮는 테두리 없는 불투명 창이다 — 열 때 그 자리를 찍은 그림을 옅게 비치는 바탕으로 쓰고
    /// (찍지 못하면 테마 바탕색), 원의 가운데는 마우스 자리다. 셸을 모르면 마우스 둘레의 원 크기 사각형만 덮는다.
    /// 바탕 그림은 패널이 갖고 닫힐 때 버린다. 고리 밖 바탕 클릭 · Esc · 휠 버튼 다시 클릭 · 화면을 연 뒤에 닫히고,
    /// 패널이 주인인 모달 창(오류 창 · 테마 창)이 떠 있는 동안은 닫히지 않는다.
    /// 메뉴 목록은 처음 열 때 한 번 조회하고 프로세스가 끝날 때까지 다시 쓴다 — 응답 칸이 빠졌으면 조회 실패 창을 띄우고 다시 쓰지 않는다.
    /// 같은 부모 아래 순서는 정렬 칸(<c>SORT_NO</c>)이고, 숫자 값이 먼저 숫자 순서로, 그다음 숫자가 아닌 값이 글자 순서로 오며 같으면 응답 순서다.
    /// 폼 이름이 있는 줄이 열 수 있는 항목이고, 없는 줄은 폴더(폴더 글리프)다. 메뉴마다 다른 아이콘은 <see cref="SetMenuIcon"/> 로 잇는다.
    ///
    /// 화면을 띄우는 방식은 <see cref="ProgramOpener"/> 가 정한다 — 비어 있으면 같은 형식의 열린 최상위 창을 앞으로 올리고, 없으면
    /// 새로 만들어 최상위 창으로 띄운다. 셸 안에 화면을 넣는 회사 셸은 <c>ModernFormBase.Host.cs</c> 의 <c>AdaptToHost()</c> 에서 처리기를 한 번 넣는다.
    /// </summary>
    public partial class ModernMenuPanelForm : ModernFormBase
    {
        private const string LoadChannel = "menu";
        private const string IconColumn = "MenuPanelIcon";
        private const string OpenableColumn = "MenuPanelOpenable";
        private const int LooseSizeDip = 696;
        private const string FolderIcon = "F12B";
        private const string ScreenIcon = "E7C3";
        private const string ThemeIcon = "E790";
        private const string ThemeButtonTip = "Theme";
        private const string OpenFailedCaption = "Menu";
        private const string OpenFailedWhy = "The screen could not be opened.";
        private const string OpenFailedNext = "Copy the details and send them to the developer.";
        private const string MissingColumnsNext =
                "Close the menu and open it again. If it keeps happening, copy the details and send them to support.";

        private static readonly Dictionary<string, string> menuIcons = new Dictionary<string, string>(StringComparer.Ordinal);

        private static ModernMenuPanelForm openPanel;
        private static DataTable cachedMenus;

        private bool messageShowing;
        private Bitmap backdrop;

        public ModernMenuPanelForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.ConfigureMenu();
            this.Disposed += OnPanelDisposed;
        }

        /// <summary>
        /// 셸이 화면을 여는 자리 — 패널이 고른 메뉴(<see cref="ModernMenuProgram"/>)를 받아 셸 안에 띄운다. 비어 있으면 최상위 창으로 띄운다.
        /// 처리기가 던진 예외는 패널이 오류 창으로 보인다(상세에 메뉴 · 폼 · 파일과 원인).
        /// </summary>
        public static Action<ModernMenuProgram> ProgramOpener { get; set; }

        /// <summary>
        /// 원형 메뉴의 가운데 원 옆에 테마 버튼(팔레트 아이콘)을 둘지 — 기본 true. 누르면 테마 창(<c>ModernThemeDialogForm</c>)이 패널 위에 열리고
        /// 메뉴는 열린 채이며, 테마 창을 닫으면 검색 칸으로 키보드 포커스가 돌아온다. 패널을 만들 때 읽으므로 메뉴를 열기 전에 정한다.
        /// </summary>
        public static bool ThemeButtonVisible { get; set; } = true;

        /// <summary>
        /// 메뉴 ID(<c>MENU_ID</c>)에 원형 메뉴의 아이콘을 잇는다 — 값은 Segoe MDL2 Assets 16진 코드(<c>"E8F1"</c>)이고 폴더 조각 · 목록 줄에 보인다
        /// (자식 없는 화면 조각에는 아이콘을 그리지 않는다). 메뉴 목록은 처음 열 때 한 번 만들어 프로세스가 끝날 때까지 다시 쓰므로 셸 시작에서
        /// 첫 메뉴를 열기 전에 부른다 — 그 뒤의 등록은 반영되지 않는다. 원형 메뉴가 그릴 수 있는 16진 코드(1 ~ FFFF)가 아니거나 빈 값이면 등록을
        /// 지우고, 등록이 없는 메뉴는 폴더 글리프다.
        /// </summary>
        public static void SetMenuIcon(string menuId, string glyphCode)
        {
            string key = menuId == null ? string.Empty : menuId.Trim();

            if (key.Length == 0)
            {
                return;
            }

            string code = glyphCode == null ? string.Empty : glyphCode.Trim();
            int parsed;

            if (code.Length < 4 || code.Length > 5
                    || !int.TryParse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed)
                    || parsed <= 0 || parsed > 0xFFFF)
            {
                menuIcons.Remove(key);
                return;
            }

            menuIcons[key] = code.ToUpperInvariant();
        }

        /// <summary>패널이 열려 있으면 닫고, 아니면 <paramref name="owner"/> 의 최상위 창 위에 마우스 자리를 가운데로 연다.</summary>
        public static void Toggle(IWin32Window owner)
        {
            if (openPanel != null && !openPanel.IsDisposed)
            {
                openPanel.Close();
                return;
            }

            ShowFor(owner);
        }

        /// <summary>패널을 연다 — 이미 열려 있으면 앞으로 올린다. <paramref name="owner"/> 가 없으면 이 프로세스의 활성 창 위에 연다.</summary>
        public static void ShowFor(IWin32Window owner)
        {
            if (openPanel != null && !openPanel.IsDisposed)
            {
                openPanel.Activate();
                return;
            }

            WindowHandle frame = RootWindowOf(owner);
            Point cursor = Cursor.Position;
            ModernMenuPanelForm panel = new ModernMenuPanelForm();

            // 등록은 창이 뜬 뒤에 한다 — 띄우다 실패하면 보이지 않는 패널이 남아 다음 호출을 가로막는다.
            try
            {
                Rectangle bounds = panel.OverlayBounds(frame, cursor);
                panel.backdrop = CaptureScreen(bounds);
                panel.radialMenu.BackdropImage = panel.backdrop;
                panel.StartPosition = FormStartPosition.Manual;
                panel.Bounds = bounds;
                panel.radialMenu.MenuCenter = new Point(cursor.X - bounds.X, cursor.Y - bounds.Y);
                panel.FormClosed += OnPanelClosed;

                if (frame != null)
                {
                    panel.Show(frame);
                }
                else
                {
                    panel.Show();
                }

                openPanel = panel;
            }
            catch (Exception)
            {
                panel.ReleaseBackdrop();
                panel.Dispose();
                throw;
            }
        }

        private static void OnPanelClosed(object sender, FormClosedEventArgs e)
        {
            if (ReferenceEquals(openPanel, sender))
            {
                openPanel = null;
            }

            ModernMenuPanelForm panel = sender as ModernMenuPanelForm;

            if (panel != null)
            {
                panel.ReleaseBackdrop();
            }
        }

        // 호스트가 Close 대신 Dispose 로 치워도(FormClosed 가 오지 않는다) 열린 패널 참조와 바탕 그림을 놓는다.
        private static void OnPanelDisposed(object sender, EventArgs e)
        {
            if (ReferenceEquals(openPanel, sender))
            {
                openPanel = null;
            }

            ModernMenuPanelForm panel = sender as ModernMenuPanelForm;

            if (panel != null)
            {
                panel.ReleaseBackdrop();
            }
        }

        private void ReleaseBackdrop()
        {
            if (this.backdrop != null)
            {
                this.backdrop.Dispose();
                this.backdrop = null;
            }
        }

        private void ConfigureMenu()
        {
            this.radialMenu.IdMember = Schemas.Menu.MenuId.Name;
            this.radialMenu.ParentIdMember = Schemas.Menu.ParentMenuId.Name;
            this.radialMenu.DisplayMember = Schemas.Menu.MenuNm.Name;
            this.radialMenu.IconMember = IconColumn;
            this.radialMenu.OpenableMember = OpenableColumn;
            this.radialMenu.ItemActivate += this.OnMenuActivate;
            this.radialMenu.CloseRequested += this.OnMenuCloseRequested;

            if (ThemeButtonVisible)
            {
                this.radialMenu.HubButtonGlyph = ThemeIcon;
                this.radialMenu.HubButtonToolTip = ThemeButtonTip;
                this.radialMenu.HubButtonClick += this.OnThemeButtonClick;
            }
        }

        // 테마 창은 패널이 주인인 모달 창이라 떠 있는 동안 패널이 닫히지 않는다. 닫힌 뒤에는 검색 칸으로 포커스를 돌린다 — 검색 · ↑↓ · Esc 가
        // 검색 칸에 붙어 있다. WPF 이벤트 처리 중에 모달 창을 띄우지 않도록 다음 차례로 미룬다.
        private void OnThemeButtonClick(object sender, EventArgs e)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke(new MethodInvoker(this.ShowThemeFromPanel));
            }
        }

        private void ShowThemeFromPanel()
        {
            if (this.IsDisposed)
            {
                return;
            }

            ModernThemeDialogForm.ShowFor(this);

            if (!this.IsDisposed)
            {
                this.radialMenu.FocusSearch();
            }
        }

        // WPF 이벤트 처리 중에 호스트를 치우지 않도록 닫기는 다음 차례로 미룬다.
        private void OnMenuCloseRequested(object sender, EventArgs e)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke(new MethodInvoker(this.Close));
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (IsDesignTime() || this.DesignMode)
            {
                return;
            }

            this.ActiveControl = this.radialMenu;
            this.radialMenu.FocusSearch();

            if (cachedMenus != null)
            {
                this.radialMenu.DataSource = cachedMenus;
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
                this.radialMenu.DataSource = null;
                this.ShowErrorMessage(
                        this.QueryFailedCaption,
                        ResponseColumns.MissingWhy,
                        MissingColumnsNext,
                        "Menus — missing column " + missing + " (received: " + ReceivedColumns(menus) + ")");
                return;
            }

            DataTable prepared = PrepareMenus(menus);
            cachedMenus = prepared;
            this.radialMenu.DataSource = prepared;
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

        // 정렬 칸 순서로 행을 다시 담고 글리프 칸 · 열 수 있음 칸을 붙인다 — 원형 메뉴는 행 순서대로 자식을 늘어놓는다.
        // 열 수 있는지는 여기서(폼 이름이 있는지) 정해 넘기므로 컨트롤은 업무 컬럼을 모른다. 원본 표는 건드리지 않는다.
        private static DataTable PrepareMenus(DataTable source)
        {
            DataTable prepared = source == null ? new DataTable() : source.Clone();

            if (!prepared.Columns.Contains(IconColumn))
            {
                prepared.Columns.Add(IconColumn, typeof(string));
            }

            if (!prepared.Columns.Contains(OpenableColumn))
            {
                prepared.Columns.Add(OpenableColumn, typeof(string));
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
                bool openable = Schemas.Menu.FormNm.Text(entry.Value).Length > 0;
                string icon;
                copy[IconColumn] = menuIcons.TryGetValue(Schemas.Menu.MenuId.Text(entry.Value), out icon)
                        ? icon
                        : (openable ? ScreenIcon : FolderIcon);
                copy[OpenableColumn] = openable ? "Y" : "N";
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
            DataRow row = SelectedRow(this.radialMenu.SelectedItem);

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

        // 덮을 자리 — 셸 창의 보이는 사각형(작업 영역 안). 그 폭 · 높이가 원 크기(LooseSizeDip)보다 작으면 모자란 변만 셸 가운데 기준으로
        // 원 크기까지 넓힌다 — 좁은 셸에서 고리가 줄어 이름이 잘리지 않게 한다(넓힌 자리는 셸 밖 화면까지 덮는다). 셸을 모르거나 셸이 화면
        // 밖이면 마우스 둘레의 원 크기 사각형만 덮는다(작업 영역 전체를 덮지 않는다). 모든 좌표는 이 프로세스의 배율 인식 기준 화면 좌표다.
        // 원 크기의 화면 픽셀은 패널이 놓일 모니터(작업 영역을 고른 그 모니터) 기준으로 LooseSize 가 정한다.
        private Rectangle OverlayBounds(WindowHandle frame, Point cursor)
        {
            Rectangle shell = frame != null ? VisibleBounds(frame.Handle) : Rectangle.Empty;

            if (shell.Width > 0 && shell.Height > 0)
            {
                Screen shellScreen = Screen.FromRectangle(shell);
                Rectangle shellArea = shellScreen.WorkingArea;
                Rectangle visible = Rectangle.Intersect(shell, shellArea);

                if (visible.Width > 0 && visible.Height > 0)
                {
                    return GrowWithin(visible, this.LooseSize(shellScreen), shellArea);
                }
            }

            Screen screen = Screen.FromPoint(cursor);
            int size = this.LooseSize(screen);
            Rectangle area = screen.WorkingArea;
            Rectangle loose = new Rectangle(cursor.X - (size / 2), cursor.Y - (size / 2), size, size);

            loose.X = Math.Max(area.Left, Math.Min(loose.X, area.Right - loose.Width));
            loose.Y = Math.Max(area.Top, Math.Min(loose.Y, area.Bottom - loose.Height));

            return Rectangle.Intersect(loose, area);
        }

        // 원 크기(LooseSizeDip)를 screen 모니터에 놓일 패널의 화면 픽셀로 바꾼다.
        private int LooseSize(Screen screen)
        {
            return LooseSizeDip * this.PanelDpi(screen) / 96;
        }

        // screen 모니터에 놓일 패널에서 원 크기를 화면 픽셀로 바꿀 때 쓰는 배율. 모니터마다 배율을 따로 받는 프로세스(모니터별 배율 인식)에서
        // WPF 가 그 모니터의 배율로 그리는지 시스템 배율로 그리는지는 호스트 설정(Switch.System.Windows.DoNotScaleForDpiChanges)에 달려 있어,
        // 보이지 않는 패널을 먼저 그 모니터에 만들고 원형 메뉴를 WPF 가 실제로 그릴 배율을 읽어 쓴다 — 큰 쪽으로만 잡으면 그 배율이 작은 앱에서
        // 패널과 바탕 캡처만 커진다(코덱스 핫픽스 6bb6a6b 검토 2026-12-05). 그 배율을 읽지 못하면 원 크기가 모자라지 않게 공용 경로의 값과
        // 그 모니터의 배율 가운데 큰 쪽이다(MonitorDpi). 그 밖의 프로세스는 공용 경로의 값 그대로다.
        private int PanelDpi(Screen screen)
        {
            int common = Math.Max(96, ScreenDpi.Of(this));

            if (!IsPerMonitorProcess())
            {
                return common;
            }

            double scale = this.WpfScaleOn(screen);

            if (scale > 0d)
            {
                return Math.Max(96, (int)Math.Ceiling((96d * scale) - 0.001d));
            }

            return MonitorDpi(screen.Bounds, common);
        }

        // 아직 핸들이 없는 패널을 screen 모니터의 작업 영역 왼쪽 위에 두고(보이지 않는다) 패널 창을 먼저 만든 뒤 그 안에 원형 메뉴의 창을 만들어,
        // WPF 가 그 모니터에서 그릴 배율을 읽는다. 부모 창이 없으면 WinForms 가 메뉴 창을 숨은 임시 창(주차 창) 아래 만들어 다른 배율을 읽을 수
        // 있어서 패널 창이 먼저다(코덱스 60ddb3bc 검토 2026-12-05). 패널이 작업 영역보다 크면 넘치는 변만 작업 영역 크기로 줄여 창 전체를 그 안에
        // 둔다 — 창이 옆 모니터에 더 많이 걸치면 Windows 가 옆 모니터의 배율을 준다(코덱스 6fa37a9f 검토 2026-12-05). 읽지 못하면 0.
        private double WpfScaleOn(Screen screen)
        {
            if (!this.IsHandleCreated)
            {
                Rectangle area = screen.WorkingArea;
                this.StartPosition = FormStartPosition.Manual;
                this.Bounds = new Rectangle(area.Location, new Size(Math.Min(this.Width, area.Width), Math.Min(this.Height, area.Height)));
            }

            if (this.Handle == IntPtr.Zero || this.radialMenu.Handle == IntPtr.Zero)
            {
                return 0d;
            }

            return this.radialMenu.DeviceScale;
        }

        // 이 프로세스가 모니터마다 배율을 따로 받는지(모니터별 배율 인식). 조회 실패 · 조회 함수가 없는 Windows(8.1 이전)는 아니라고 본다.
        private static bool IsPerMonitorProcess()
        {
            try
            {
                int awareness;
                return GetProcessDpiAwareness(IntPtr.Zero, out awareness) == 0 && awareness == ProcessPerMonitorDpiAware;
            }
            catch (Exception failure) when (failure is DllNotFoundException || failure is EntryPointNotFoundException)
            {
                return false;
            }
        }

        // 패널이 놓일 모니터(monitorBounds = 그 모니터의 화면 사각형)의 배율과 공용 경로의 값(common) 가운데 큰 쪽 — WPF 가 그릴 배율을
        // 읽지 못했을 때 어느 쪽으로 그려도 원 크기가 모자라지 않게 한다. 크게 잡힌 쪽에서는 패널만 넓어지고 메뉴는 축척 1 을 넘지 않는다.
        // 셸 창의 배율은 셸이 두 모니터에 걸치거나 셸 창만 배율 인식이 다르면 패널이 놓일 모니터와 어긋나 쓰지 않는다(코덱스 검토
        // 2026-12-04 · 12-05). 조회 실패 · 조회 함수가 없는 Windows(8.1 이전)는 공용 경로의 값 그대로다.
        private static int MonitorDpi(Rectangle monitorBounds, int common)
        {
            try
            {
                NativeRect bounds;
                bounds.Left = monitorBounds.Left;
                bounds.Top = monitorBounds.Top;
                bounds.Right = monitorBounds.Right;
                bounds.Bottom = monitorBounds.Bottom;

                IntPtr monitor = MonitorFromRect(ref bounds, MonitorDefaultToNull);
                uint dpiX;
                uint dpiY;

                if (monitor == IntPtr.Zero || GetDpiForMonitor(monitor, MdtEffectiveDpi, out dpiX, out dpiY) != 0 || dpiX == 0)
                {
                    return common;
                }

                return Math.Max(common, (int)dpiX);
            }
            catch (Exception failure) when (failure is DllNotFoundException || failure is EntryPointNotFoundException)
            {
                return common;
            }
        }

        // 작업 영역 안에 든 사각형의 폭 · 높이를 least 까지 늘린다 — 작업 영역의 같은 변을 넘지 않고, 이미 그보다 큰 변은 그대로다.
        // 가운데를 지켜 늘린 뒤 작업 영역 안으로 민다.
        private static Rectangle GrowWithin(Rectangle bounds, int least, Rectangle area)
        {
            int width = Math.Max(bounds.Width, Math.Min(least, area.Width));
            int height = Math.Max(bounds.Height, Math.Min(least, area.Height));
            int left = bounds.Left - ((width - bounds.Width) / 2);
            int top = bounds.Top - ((height - bounds.Height) / 2);

            left = Math.Max(area.Left, Math.Min(left, area.Right - width));
            top = Math.Max(area.Top, Math.Min(top, area.Bottom - height));

            return new Rectangle(left, top, width, height);
        }

        // 덮을 자리의 화면을 찍는다 — 옅게 비치는 바탕으로 쓴다. 찍지 못하면 null 이고 테마 바탕색으로 연다.
        private static Bitmap CaptureScreen(Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return null;
            }

            Bitmap bitmap = null;

            try
            {
                bitmap = new Bitmap(bounds.Width, bounds.Height);

                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                }

                return bitmap;
            }
            catch (Exception failure) when (failure is ExternalException || failure is ArgumentException)
            {
                if (bitmap != null)
                {
                    bitmap.Dispose();
                }

                return null;
            }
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

        private const int ProcessPerMonitorDpiAware = 2;

        private const uint MonitorDefaultToNull = 0;

        private const int MdtEffectiveDpi = 0;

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

        [DllImport("shcore.dll")]
        private static extern int GetProcessDpiAwareness(IntPtr process, out int awareness);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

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
