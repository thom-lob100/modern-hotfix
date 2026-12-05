using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.WinForms.Controls.Selection
{
    /// <summary>
    /// 원형(방사형) 메뉴 — WPF <c>ModernRadialMenuControl</c> 을 ElementHost 로 호스팅한다(2026-11-26).
    ///
    /// 트리(<see cref="ModernTreeView"/>)와 같은 평면 자기참조 표(키 · 부모 키 · 이름)를 <see cref="DataSource"/> 로 받는다.
    /// 열 수 있는 항목인지는 <see cref="OpenableMember"/> 컬럼의 값("Y" · "1" · "true")으로 가린다 — 컨트롤은 업무 컬럼을 모른다.
    /// 열 수 있는 항목을 누르거나 Enter 를 누르면 <see cref="ItemActivate"/> 가 오고, 처리기는 <see cref="SelectedValue"/> ·
    /// <see cref="SelectedItem"/>(원본 행)으로 항목을 읽는다. 고리 밖 바탕을 누르면 <see cref="CloseRequested"/> 가 온다.
    /// 바탕 그림(<see cref="BackdropImage"/>)은 넣는 순간 복사하므로 원본 그림은 부르는 쪽이 갖고 버린다.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ItemActivate")]
    public class ModernRadialMenu : WpfElementHostBase<Modern.Lab.Controls.Wpf.Selection.ModernRadialMenuControl>
    {
        private object dataSource;
        private Image backdropImage;
        private Point menuCenter;
        private bool hasMenuCenter;

        // 디자인 타임 WPF 생성이 실패한 경우(Wpf == null)에도 속성 그리드가 동작하도록 하는 폴백 저장소.
        private string fallbackIdMember = string.Empty;
        private string fallbackParentIdMember = string.Empty;
        private string fallbackDisplayMember = string.Empty;
        private string fallbackIconMember = string.Empty;
        private string fallbackOpenableMember = string.Empty;
        private string fallbackEmptyText = "No menus";
        private string fallbackSearchHint = "Type to search";
        private string fallbackHubButtonGlyph = string.Empty;
        private string fallbackHubButtonToolTip = string.Empty;

        /// <summary>열 수 있는 항목을 누르거나 Enter 를 누를 때 발생한다.</summary>
        public event EventHandler ItemActivate;

        /// <summary>고리 밖 바탕을 눌렀을 때 발생한다 — 닫는 일은 부르는 쪽이 한다.</summary>
        public event EventHandler CloseRequested;

        /// <summary>가운데 원 옆 버튼(<see cref="HubButtonGlyph"/>)을 눌렀을 때 발생한다 — 무엇을 할지는 부르는 쪽이 정한다.</summary>
        public event EventHandler HubButtonClick;

        /// <summary>기본 크기(<see cref="DefaultSize"/>)로 컨트롤을 생성한다.</summary>
        public ModernRadialMenu()
        {
            if (this.Wpf != null)
            {
                this.Wpf.ItemActivate += this.OnWpfItemActivate;
                this.Wpf.CloseRequested += this.OnWpfCloseRequested;
                this.Wpf.HubButtonClick += this.OnWpfHubButtonClick;
                this.Wpf.DpiScaleChanged += this.OnWpfDpiScaleChanged;
            }
        }

        /// <summary>
        /// 메뉴 행 목록: 키/부모 키/이름 컬럼을 가진 DataTable, DataView, IList 또는 임의의 IEnumerable. null 이면 비운다.
        /// DataTable/DataView 소스는 멤버 컬럼이 없으면 빈 컬럼으로 보장한다.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object DataSource
        {
            get
            {
                return this.dataSource;
            }
            set
            {
                this.dataSource = value;

                DataSourceConverter.EnsureColumns(value, new string[]
                {
                    this.IdMember, this.ParentIdMember, this.DisplayMember, this.IconMember, this.OpenableMember
                });

                if (this.Wpf != null)
                {
                    // 같은 표를 다시 넣어도 다시 짓고 마지막으로 연 항목을 비운다 — 같은 인스턴스면 WPF 쪽 값이 바뀌지 않아 그냥 두면 다시 짓지 않는다.
                    this.Wpf.ItemsSource = null;
                    this.Wpf.ItemsSource = DataSourceConverter.ToItemsSource(value);
                }
            }
        }

        /// <summary>항목 키로 사용할 컬럼/속성 이름.</summary>
        [Category("Modern")]
        [Description("Column/property name used as the item key")]
        [DefaultValue("")]
        public string IdMember
        {
            get { return this.Wpf != null ? this.Wpf.IdMemberPath : this.fallbackIdMember; }
            set
            {
                this.fallbackIdMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.IdMemberPath = value;
                }
            }
        }

        /// <summary>부모 키로 사용할 컬럼/속성 이름.</summary>
        [Category("Modern")]
        [Description("Column/property name used as the parent key")]
        [DefaultValue("")]
        public string ParentIdMember
        {
            get { return this.Wpf != null ? this.Wpf.ParentIdMemberPath : this.fallbackParentIdMember; }
            set
            {
                this.fallbackParentIdMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.ParentIdMemberPath = value;
                }
            }
        }

        /// <summary>항목 표시 글자로 사용할 컬럼/속성 이름.</summary>
        [Category("Modern")]
        [Description("Column/property name used as the item text")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get { return this.Wpf != null ? this.Wpf.DisplayMemberPath : this.fallbackDisplayMember; }
            set
            {
                this.fallbackDisplayMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.DisplayMemberPath = value;
                }
            }
        }

        /// <summary>글리프 컬럼/속성 이름 — 값은 Segoe MDL2 Assets 16진 코드("F12B"). 비었거나 해석할 수 없으면 글리프 없음.</summary>
        [Category("Modern")]
        [Description("Column/property name for the item glyph — an MDL2 hex code")]
        [DefaultValue("")]
        public string IconMember
        {
            get { return this.Wpf != null ? this.Wpf.IconMemberPath : this.fallbackIconMember; }
            set
            {
                this.fallbackIconMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.IconMemberPath = value;
                }
            }
        }

        /// <summary>열 수 있는 항목인지 알리는 컬럼/속성 이름 — "Y" · "1" · "true" 면 열 수 있고, 그 밖은 폴더다.</summary>
        [Category("Modern")]
        [Description("Column/property name that marks an item as openable (Y / 1 / true); other items are folders")]
        [DefaultValue("")]
        public string OpenableMember
        {
            get { return this.Wpf != null ? this.Wpf.OpenableMemberPath : this.fallbackOpenableMember; }
            set
            {
                this.fallbackOpenableMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.OpenableMemberPath = value;
                }
            }
        }

        /// <summary>항목이 하나도 없을 때 가운데 원에 보이는 문구.</summary>
        [Category("Modern")]
        [Description("Message shown in the center when there are no items")]
        [DefaultValue("No menus")]
        [Localizable(true)]
        public string EmptyText
        {
            get { return this.Wpf != null ? this.Wpf.EmptyText : this.fallbackEmptyText; }
            set
            {
                this.fallbackEmptyText = value;

                if (this.Wpf != null)
                {
                    this.Wpf.EmptyText = value;
                }
            }
        }

        /// <summary>검색 칸이 비었을 때의 안내 문구.</summary>
        [Category("Modern")]
        [Description("Hint shown in the search box while it is empty")]
        [DefaultValue("Type to search")]
        [Localizable(true)]
        public string SearchHint
        {
            get { return this.Wpf != null ? this.Wpf.SearchHint : this.fallbackSearchHint; }
            set
            {
                this.fallbackSearchHint = value;

                if (this.Wpf != null)
                {
                    this.Wpf.SearchHint = value;
                }
            }
        }

        /// <summary>
        /// 가운데 원 오른쪽 아래 가장자리의 작은 버튼 글리프 — Segoe MDL2 Assets 16진 코드("E790"). 비었거나 해석할 수 없으면 버튼이 없다.
        /// 누르면 <see cref="HubButtonClick"/> 이고, 가운데 원 · 바탕 클릭으로 넘어가지 않으며 키보드 포커스를 가져가지 않는다.
        /// </summary>
        [Category("Modern")]
        [Description("MDL2 hex code of the small button on the hub edge; empty hides the button")]
        [DefaultValue("")]
        public string HubButtonGlyph
        {
            get { return this.Wpf != null ? this.Wpf.HubButtonGlyph : this.fallbackHubButtonGlyph; }
            set
            {
                this.fallbackHubButtonGlyph = value;

                if (this.Wpf != null)
                {
                    this.Wpf.HubButtonGlyph = value;
                }
            }
        }

        /// <summary>가운데 원 옆 버튼의 풍선 도움말. 비면 풍선이 없다.</summary>
        [Category("Modern")]
        [Description("Tooltip of the small button on the hub edge")]
        [DefaultValue("")]
        [Localizable(true)]
        public string HubButtonToolTip
        {
            get { return this.Wpf != null ? this.Wpf.HubButtonToolTip : this.fallbackHubButtonToolTip; }
            set
            {
                this.fallbackHubButtonToolTip = value;

                if (this.Wpf != null)
                {
                    this.Wpf.HubButtonToolTip = value;
                }
            }
        }

        /// <summary>
        /// 고리 뒤에 깔 바탕 그림 — 흐리지 않고 깔고 덮는 색을 옅게 얹어 비치게 한다. 넣는 순간 복사하므로 원본 그림은 부르는 쪽이 갖고 버린다.
        /// null 이면 테마 바탕색.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image BackdropImage
        {
            get
            {
                return this.backdropImage;
            }
            set
            {
                this.backdropImage = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BackdropSource = ToBitmapSource(value);
                }
            }
        }

        /// <summary>
        /// 원의 중심(이 컨트롤의 클라이언트 픽셀 좌표). 고리가 컨트롤 밖으로 나가면 안쪽으로 민다. 넣지 않으면 컨트롤 가운데.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Point MenuCenter
        {
            get
            {
                return this.menuCenter;
            }
            set
            {
                this.menuCenter = value;
                this.hasMenuCenter = true;
                this.ApplyMenuCenter();
            }
        }

        /// <summary>
        /// 기본 크기 — 100% 배율에서 고리 셋이 줄지 않고(축척 1) 다 드는 696×696 이다(메뉴 패널 창과 같다). 생성자가 아니라 여기서 정해
        /// 디자이너에서 크기를 초기화해도 상위 기본값(200×100)이 아니라 이 값으로 돌아온다.
        /// </summary>
        protected override Size DefaultSize
        {
            get { return new Size(696, 696); }
        }

        /// <summary>마지막으로 연 항목의 키. 아직 열지 않았으면 null.</summary>
        [Browsable(false)]
        public object SelectedValue
        {
            get { return this.Wpf != null ? this.Wpf.SelectedValue : null; }
        }

        /// <summary>마지막으로 연 항목의 원본 행(DataRowView 등). 아직 열지 않았으면 null.</summary>
        [Browsable(false)]
        public object SelectedItem
        {
            get { return this.Wpf != null ? this.Wpf.SelectedItem : null; }
        }

        /// <summary>
        /// WPF 가 이 메뉴를 실제로 그리는 배율(1 = 96 DPI). 핸들이 생겨 WPF 가 창에 붙은 뒤에 읽고, 아직 붙지 않았으면 0 이다.
        /// 모니터별 배율 인식 앱에서 WPF 가 모니터의 배율을 따르는지 시스템 배율을 따르는지는 호스트 설정에 달려 있어, 메뉴 크기를 화면 픽셀로
        /// 잡는 쪽이 이 값으로 확인한다(코덱스 검토 2026-12-05).
        /// </summary>
        [Browsable(false)]
        public double DeviceScale
        {
            get
            {
                if (this.Wpf == null)
                {
                    return 0d;
                }

                System.Windows.PresentationSource source = System.Windows.PresentationSource.FromVisual(this.Wpf);

                if (source == null || source.CompositionTarget == null)
                {
                    return 0d;
                }

                double scale = source.CompositionTarget.TransformToDevice.M11;
                return scale > 0d ? scale : 0d;
            }
        }

        /// <summary>검색 칸에 키보드 포커스를 준다 — 창을 띄운 뒤 부른다.</summary>
        public void FocusSearch()
        {
            if (this.Wpf == null)
            {
                return;
            }

            this.Focus();
            this.Wpf.FocusSearch();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.ApplyMenuCenter();
        }

        // 창을 배율이 다른 모니터로 옮겨 WPF 배율이 바뀌면 같은 픽셀 중심을 새 배율로 다시 바꾼다(코덱스 검토 2026-12-05).
        private void OnWpfDpiScaleChanged(object sender, EventArgs e)
        {
            this.ApplyMenuCenter();
        }

        // 클라이언트 픽셀 → WPF DIP. WPF 가 창에 붙은 뒤에는 그 창이 실제로 그리는 배율로 바꾼다 — 모니터별 배율 인식 앱에서 WPF 도
        // 모니터별로 그리면 그 배율이 공용 배율(ScreenDpi)과 다를 수 있어서다(코덱스 검토 2026-12-05). 붙기 전에는 ScreenDpi 로 읽고
        // (Control.DeviceDpi 를 쓰지 않는다) 핸들이 생기면 OnHandleCreated 가, WPF 배율이 바뀌면 OnWpfDpiScaleChanged 가 다시 부른다.
        private void ApplyMenuCenter()
        {
            if (this.Wpf == null || !this.hasMenuCenter)
            {
                return;
            }

            double scaleX = 96d / Math.Max(96, ScreenDpi.Of(this));
            double scaleY = scaleX;
            System.Windows.PresentationSource source = System.Windows.PresentationSource.FromVisual(this.Wpf);

            if (source != null && source.CompositionTarget != null)
            {
                System.Windows.Media.Matrix fromDevice = source.CompositionTarget.TransformFromDevice;

                if (fromDevice.M11 > 0d && fromDevice.M22 > 0d)
                {
                    scaleX = fromDevice.M11;
                    scaleY = fromDevice.M22;
                }
            }

            this.Wpf.MenuCenter = new System.Windows.Point(this.menuCenter.X * scaleX, this.menuCenter.Y * scaleY);
        }

        // System.Drawing 그림 → 얼린 WPF 그림(복사본). 변환하지 못하면 null — 테마 바탕색으로 연다.
        private static BitmapSource ToBitmapSource(Image image)
        {
            if (image == null)
            {
                return null;
            }

            try
            {
                using (MemoryStream stream = new MemoryStream())
                {
                    image.Save(stream, ImageFormat.Png);
                    stream.Position = 0;

                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void OnWpfItemActivate(object sender, EventArgs e)
        {
            EventHandler handler = this.ItemActivate;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnWpfCloseRequested(object sender, EventArgs e)
        {
            EventHandler handler = this.CloseRequested;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void OnWpfHubButtonClick(object sender, EventArgs e)
        {
            EventHandler handler = this.HubButtonClick;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
