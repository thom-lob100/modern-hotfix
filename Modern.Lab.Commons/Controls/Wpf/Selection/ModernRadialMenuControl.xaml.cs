using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Modern.Lab.Controls.Wpf.Common;

namespace Modern.Lab.Controls.Wpf.Selection
{
    /// <summary>
    /// 원형(방사형) 메뉴 — 평면 자기참조 목록(키 · 부모 키 · 이름)을 가운데 원과 고리 셋으로 펼친다(2026-11-26).
    ///
    /// - 안쪽 고리는 최상위 항목이다. 최상위가 하나뿐이면 그 아래부터 시작하고(가운데 원에 그 이름), 부모가 목록에 없는 줄은 최상위로 본다.
    /// - 폴더 조각을 가리켜 잠깐(Duration.RadialExpandDelay) 머물면 그 방향으로 다음 고리가 펼쳐진다. 셋째 고리의 폴더를 누르면 한 단계 안으로 들어가고, 가운데 원을 누르면 위로 올라간다.
    /// - 열 수 있는 항목(<see cref="OpenableMemberPath"/> 가 참)을 누르거나 Enter 를 누르면 <see cref="ItemActivate"/> 가 온다 —
    ///   처리기는 <see cref="SelectedValue"/> · <see cref="SelectedItem"/>(원본 행)으로 항목을 읽는다.
    /// - 한 고리에 13개 이상이면 열두 번째 조각이 More 가 되어 나머지를 목록으로 보인다. 목록의 폴더도 눌러 들어간다.
    /// - 글자를 치면 고리 대신 검색 결과 목록이 뜬다(↑↓ · Enter). 검색 중의 Esc 는 검색만 지우고, 그 밖의 Esc 는 처리하지 않아 호스트가 받는다.
    /// - 고리 셋이 들어갈 자리가 모자라면 고리를 줄이고, 글자를 담을 수 없을 만큼 좁으면 고리 대신 목록으로 보인다.
    /// - 고리 밖 바탕을 누르면 <see cref="CloseRequested"/> 가 온다 — 닫는 일은 호스트가 한다.
    ///
    /// 소스나 멤버 경로가 바뀔 때마다 다시 만들므로 할당 순서는 상관없다. 색 · 크기는 디자인 토큰에서만 온다.
    /// </summary>
    public partial class ModernRadialMenuControl : UserControl
    {
        private const int MaxRingItems = 12;
        private const int RingCount = 3;
        private const double MinScale = 0.72d;
        private const double EdgeMargin = 12d;
        private const double ListWidth = 340d;
        private const double ListMinHeight = 96d;
        private const double ListMaxHeight = 360d;
        private const double ListChromeHeight = 48d;
        private const double ListRowFloor = 32d;
        private const double ListReadableWidth = 200d;
        private const double ListGlyphWidth = 20d;
        private const double ListNameFloor = 32d;
        private const double LayoutSlack = 0.5d;
        private const double LayoutEpsilon = 0.001d;
        private const int HubButtonPushLimit = 40;
        private const double LabelWidthStep = 4d;
        private const double LabelMinWidth = 16d;
        private static readonly double[] labelShifts = { 0d, -3d, 3d, -6d, 6d };
        private const double PathMaxShare = 0.4d;
        private const string BackGlyph = "";
        private const string FolderGlyph = "";
        private const double SearchingRingOpacity = 0.45d;
        private const string MoreGlyph = "";

        /// <summary>항목 목록. DataView/IList 등 임의의 IEnumerable.</summary>
        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                "ItemsSource", typeof(IEnumerable), typeof(ModernRadialMenuControl),
                new PropertyMetadata(null, OnSourceChanged));

        /// <summary>항목 키 컬럼/속성 이름.</summary>
        public static readonly DependencyProperty IdMemberPathProperty =
            DependencyProperty.Register(
                "IdMemberPath", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnSourceChanged));

        /// <summary>부모 키 컬럼/속성 이름.</summary>
        public static readonly DependencyProperty ParentIdMemberPathProperty =
            DependencyProperty.Register(
                "ParentIdMemberPath", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnSourceChanged));

        /// <summary>표시 글자 컬럼/속성 이름.</summary>
        public static readonly DependencyProperty DisplayMemberPathProperty =
            DependencyProperty.Register(
                "DisplayMemberPath", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnSourceChanged));

        /// <summary>글리프 컬럼/속성 이름 — 값은 Segoe MDL2 Assets 16진 코드("F12B"). 비었거나 해석할 수 없으면 글리프 없음.</summary>
        public static readonly DependencyProperty IconMemberPathProperty =
            DependencyProperty.Register(
                "IconMemberPath", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnSourceChanged));

        /// <summary>열 수 있는 항목인지 알리는 컬럼/속성 이름 — "Y" · "1" · "true" 면 열 수 있고, 그 밖은 폴더다.</summary>
        public static readonly DependencyProperty OpenableMemberPathProperty =
            DependencyProperty.Register(
                "OpenableMemberPath", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnSourceChanged));

        /// <summary>바탕 그림 — 흐리지 않고 깔고 덮는 색을 옅게 얹어 비치게 한다. null 이면 테마 바탕색.</summary>
        public static readonly DependencyProperty BackdropSourceProperty =
            DependencyProperty.Register(
                "BackdropSource", typeof(ImageSource), typeof(ModernRadialMenuControl),
                new PropertyMetadata(null, OnBackdropChanged));

        /// <summary>원의 중심(DIP, 컨트롤 기준). NaN 이면 컨트롤 가운데.</summary>
        public static readonly DependencyProperty MenuCenterProperty =
            DependencyProperty.Register(
                "MenuCenter", typeof(Point), typeof(ModernRadialMenuControl),
                new PropertyMetadata(new Point(double.NaN, double.NaN), OnLayoutInputChanged));

        /// <summary>항목이 하나도 없을 때 가운데 원에 보이는 문구.</summary>
        public static readonly DependencyProperty EmptyTextProperty =
            DependencyProperty.Register(
                "EmptyText", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata("No menus", OnLayoutInputChanged));

        /// <summary>검색 칸이 비었을 때의 안내 문구.</summary>
        public static readonly DependencyProperty SearchHintProperty =
            DependencyProperty.Register(
                "SearchHint", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata("Type to search"));

        /// <summary>가운데 원 옆 버튼의 글리프 — Segoe MDL2 Assets 16진 코드("E790"). 비었거나 해석할 수 없으면 버튼을 숨긴다.</summary>
        public static readonly DependencyProperty HubButtonGlyphProperty =
            DependencyProperty.Register(
                "HubButtonGlyph", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnHubButtonGlyphChanged));

        /// <summary>가운데 원 옆 버튼의 풍선 도움말이자 화면 읽기 이름. 비면 풍선이 없다.</summary>
        public static readonly DependencyProperty HubButtonToolTipProperty =
            DependencyProperty.Register(
                "HubButtonToolTip", typeof(string), typeof(ModernRadialMenuControl),
                new PropertyMetadata(string.Empty, OnHubButtonToolTipChanged));

        private readonly List<MenuNode> roots = new List<MenuNode>();
        private readonly List<MenuNode> allNodes = new List<MenuNode>();
        private readonly MenuNode[] selection = new MenuNode[RingCount - 1];

        private MenuNode autoRoot;
        private MenuNode centerNode;
        private MenuNode browseNode;
        private ListPurpose listPurpose;
        private List<MenuNode> moreNodes = new List<MenuNode>();
        private string moreTitle = string.Empty;
        private bool layoutPending;
        private bool enterHeld;
        private bool rowsUnchanged;
        private bool revealingSelection;
        private bool browseMode;
        private bool listBesideHub;
        private double hubRadius;
        private double hubButtonReach;
        private readonly Stack<MenuNode> insideTrail = new Stack<MenuNode>();
        // 필드 초기화로 만든다 — 기본 스타일 · XAML 이 InitializeComponent 중에 속성을 넣어 RequestLayout(→ CancelExpand)이 불려도 타이머가 있다.
        private readonly DispatcherTimer expandTimer = new DispatcherTimer(DispatcherPriority.Normal);
        private SegmentInfo pendingExpand;

        /// <summary>열 수 있는 항목을 누르거나 Enter 를 누를 때 발생한다.</summary>
        public event EventHandler ItemActivate;

        /// <summary>고리 밖 바탕을 눌렀을 때 발생한다 — 닫는 일은 호스트가 한다.</summary>
        public event EventHandler CloseRequested;

        /// <summary>가운데 원 옆 버튼을 눌렀을 때 발생한다 — 무엇을 할지는 호스트가 정한다.</summary>
        public event EventHandler HubButtonClick;

        // 화면 배율(DPI)이 바뀐 뒤 — 래퍼가 클라이언트 픽셀로 받은 중심을 새 배율로 다시 바꾼다(코덱스 검토 2026-12-05).
        internal event EventHandler DpiScaleChanged;

        public ModernRadialMenuControl()
        {
            this.expandTimer.Tick += this.OnExpandTimerTick;
            this.InitializeComponent();
            this.SizeChanged += this.OnSizeChanged;
            this.Loaded += this.OnLoaded;
            this.Unloaded += this.OnUnloaded;
            this.IsVisibleChanged += this.OnIsVisibleChanged;
        }

        // 숨겨진 동안의 스크롤은 목록을 움직이지 못한다 — 다시 보일 때 고른 줄이 가려졌으면 보이게 한다. 숨으면 기다리던 펼침을 버린다.
        private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue)
            {
                this.RevealSelectionLater();
            }
            else
            {
                this.CancelExpand();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            this.CancelExpand();
        }

        // WPF 가 창의 새 배율을 적용한 뒤에 불린다(창이 배율을 바꾼 다음 시각 트리에 알린다) — 그때 래퍼에 알린다.
        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);

            EventHandler handler = this.DpiScaleChanged;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        // 목록 카드가 무엇을 보이는지 — 없음 · 검색 결과 · More 의 나머지 · More 에서 들어간 화면(자식이 있는 화면)의 안.
        private enum ListPurpose
        {
            None,
            Search,
            More,
            Inside
        }

        // 목록 줄의 종류 — 위로 가는 Back, 들어간 화면 자신을 여는 Open, 그 밖의 항목.
        private enum ListRowKind
        {
            Item,
            Back,
            Open
        }

        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)this.GetValue(ItemsSourceProperty); }
            set { this.SetValue(ItemsSourceProperty, value); }
        }

        public string IdMemberPath
        {
            get { return (string)this.GetValue(IdMemberPathProperty); }
            set { this.SetValue(IdMemberPathProperty, value); }
        }

        public string ParentIdMemberPath
        {
            get { return (string)this.GetValue(ParentIdMemberPathProperty); }
            set { this.SetValue(ParentIdMemberPathProperty, value); }
        }

        public string DisplayMemberPath
        {
            get { return (string)this.GetValue(DisplayMemberPathProperty); }
            set { this.SetValue(DisplayMemberPathProperty, value); }
        }

        public string IconMemberPath
        {
            get { return (string)this.GetValue(IconMemberPathProperty); }
            set { this.SetValue(IconMemberPathProperty, value); }
        }

        public string OpenableMemberPath
        {
            get { return (string)this.GetValue(OpenableMemberPathProperty); }
            set { this.SetValue(OpenableMemberPathProperty, value); }
        }

        public ImageSource BackdropSource
        {
            get { return (ImageSource)this.GetValue(BackdropSourceProperty); }
            set { this.SetValue(BackdropSourceProperty, value); }
        }

        public Point MenuCenter
        {
            get { return (Point)this.GetValue(MenuCenterProperty); }
            set { this.SetValue(MenuCenterProperty, value); }
        }

        public string EmptyText
        {
            get { return (string)this.GetValue(EmptyTextProperty); }
            set { this.SetValue(EmptyTextProperty, value); }
        }

        public string SearchHint
        {
            get { return (string)this.GetValue(SearchHintProperty); }
            set { this.SetValue(SearchHintProperty, value); }
        }

        public string HubButtonGlyph
        {
            get { return (string)this.GetValue(HubButtonGlyphProperty); }
            set { this.SetValue(HubButtonGlyphProperty, value); }
        }

        public string HubButtonToolTip
        {
            get { return (string)this.GetValue(HubButtonToolTipProperty); }
            set { this.SetValue(HubButtonToolTipProperty, value); }
        }

        /// <summary>마지막으로 연 항목의 키. 아직 열지 않았으면 null.</summary>
        public object SelectedValue { get; private set; }

        /// <summary>마지막으로 연 항목의 원본 행(DataRowView 등). 아직 열지 않았으면 null.</summary>
        public object SelectedItem { get; private set; }

        /// <summary>검색 칸에 키보드 포커스를 준다 — 호스트가 창을 띄운 뒤 부른다.</summary>
        public void FocusSearch()
        {
            this.Dispatcher.BeginInvoke(
                    DispatcherPriority.Input,
                    new Action(delegate
                    {
                        this.SearchBox.Focus();
                        Keyboard.Focus(this.SearchBox);
                    }));
        }

        // 글리프가 바뀌면 버튼이 생기거나 없어지고 목록 자리도 버튼을 피하므로 다시 배치한다(같은 목록이면 고른 줄은 남는다 — FillList).
        private static void OnHubButtonGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernRadialMenuControl control = d as ModernRadialMenuControl;

            if (control != null)
            {
                control.HubButtonText.Text = ResolveGlyph(control.HubButtonGlyph);
                control.RequestLayout();
            }
        }

        // 도움말은 풍선 글과 화면 읽기 이름(아이콘 글자 대신 읽힌다)만 바꾼다 — 다시 배치하지 않는다.
        private static void OnHubButtonToolTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernRadialMenuControl control = d as ModernRadialMenuControl;

            if (control == null)
            {
                return;
            }

            string tip = control.HubButtonToolTip;
            control.HubButton.ToolTip = string.IsNullOrEmpty(tip) ? null : tip;
            AutomationProperties.SetName(control.HubButton, tip ?? string.Empty);
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernRadialMenuControl control = d as ModernRadialMenuControl;

            if (control != null)
            {
                control.RebuildNodes();
            }
        }

        private static void OnLayoutInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernRadialMenuControl control = d as ModernRadialMenuControl;

            if (control != null)
            {
                control.RequestLayout();
            }
        }

        private static void OnBackdropChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ModernRadialMenuControl control = d as ModernRadialMenuControl;

            if (control != null)
            {
                control.BackdropView.Source = e.NewValue as ImageSource;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            this.RequestLayout();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            this.RequestLayout();
        }

        // ===== 항목 구성 =====

        // 평면 목록을 부모-자식으로 잇는다 — 키가 없거나 겹치는 줄은 건너뛰고, 부모가 없거나 순환을 닫는 연결은 최상위로 올린다.
        private void RebuildNodes()
        {
            this.roots.Clear();
            this.allNodes.Clear();
            this.autoRoot = null;
            this.centerNode = null;
            this.browseNode = null;
            this.ClearSelection(0);
            this.listPurpose = ListPurpose.None;
            this.insideTrail.Clear();
            this.SelectedValue = null;
            this.SelectedItem = null;

            IEnumerable source = this.ItemsSource;

            if (source != null && !string.IsNullOrEmpty(this.IdMemberPath))
            {
                Dictionary<string, MenuNode> byKey = new Dictionary<string, MenuNode>();
                List<KeyValuePair<MenuNode, string>> parents = new List<KeyValuePair<MenuNode, string>>();

                foreach (object row in source)
                {
                    object id = MemberPathReader.Read(row, this.IdMemberPath);
                    string key = ToKeyString(id);

                    if (key.Length == 0 || byKey.ContainsKey(key))
                    {
                        continue;
                    }

                    MenuNode node = new MenuNode(
                            id,
                            key,
                            MemberPathReader.ReadDisplayText(row, this.DisplayMemberPath),
                            ResolveGlyph(MemberPathReader.Read(row, this.IconMemberPath)),
                            IsTrue(MemberPathReader.Read(row, this.OpenableMemberPath)),
                            row);

                    byKey.Add(key, node);
                    this.allNodes.Add(node);
                    parents.Add(new KeyValuePair<MenuNode, string>(
                            node, ToKeyString(MemberPathReader.Read(row, this.ParentIdMemberPath))));
                }

                foreach (KeyValuePair<MenuNode, string> entry in parents)
                {
                    MenuNode parent;

                    if (entry.Value.Length > 0
                            && entry.Value != entry.Key.Key
                            && byKey.TryGetValue(entry.Value, out parent)
                            && !WouldCreateCycle(entry.Key, parent))
                    {
                        entry.Key.Parent = parent;
                        parent.Children.Add(entry.Key);
                    }
                    else
                    {
                        this.roots.Add(entry.Key);
                    }
                }
            }

            if (this.roots.Count == 1 && this.roots[0].Children.Count > 0 && !this.roots[0].Openable)
            {
                this.autoRoot = this.roots[0];
            }

            if (this.SearchBox.Text.Length > 0)
            {
                this.SearchBox.Text = string.Empty;
            }

            this.RequestLayout();
        }

        private static bool WouldCreateCycle(MenuNode node, MenuNode proposedParent)
        {
            MenuNode ancestor = proposedParent;

            while (ancestor != null)
            {
                if (ReferenceEquals(ancestor, node))
                {
                    return true;
                }

                ancestor = ancestor.Parent;
            }

            return false;
        }

        // 지금 안쪽 고리에 놓이는 항목들 — 들어간 폴더가 있으면 그 자식, 없으면 최상위(하나뿐이면 그 아래).
        private List<MenuNode> TopItems()
        {
            if (this.centerNode != null)
            {
                return this.centerNode.Children;
            }

            return this.autoRoot != null ? this.autoRoot.Children : this.roots;
        }

        private void ClearSelection(int fromRing)
        {
            for (int i = fromRing; i < this.selection.Length; i++)
            {
                this.selection[i] = null;
            }
        }

        // ===== 배치 =====

        // 배치는 DataBind 차례에 한 번 모아 한다 — 디자인 타임 스냅숏도 이 차례까지 소화한 뒤 찍으므로 미리보기에 반영된다
        // (docs/design-notes.md 5-1). 크기 변화(SizeChanged)는 배치 중에 오므로 다음 차례의 ActualWidth 는 새 값이다.
        // 배치를 요청하는 순간 기다리던 펼침을 버린다 — 펼침 타이머(Normal)가 DataBind 차례의 배치보다 먼저 울려 바뀌기 전 조각을 고르지 않게 한다.
        private void RequestLayout()
        {
            this.CancelExpand();

            if (this.layoutPending)
            {
                return;
            }

            this.layoutPending = true;
            this.Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(this.LayoutAll));
        }

        private void LayoutAll()
        {
            this.layoutPending = false;
            this.CancelExpand();
            this.CloseSegmentToolTips();
            this.RingCanvas.Children.Clear();

            Size area = new Size(this.ActualWidth, this.ActualHeight);

            if (area.Width <= 0d || area.Height <= 0d)
            {
                return;
            }

            double hub = this.Token("Size.RadialHub", 54d);
            double band = this.Token("Size.RadialBand", 88d);
            double gap = this.Token("Size.RadialGap", 6d);
            double outer = hub + (RingCount * (gap + band));
            double scale = RadialMenuLayout.FitScale(area, outer, EdgeMargin);

            this.browseMode = scale < MinScale;

            // 좁은 창 — 고리 대신 목록이다. 가운데 원(검색 칸)은 작게 위쪽에 남기고, 높이가 모자라면 원을 목록 왼쪽에 둔다.
            if (this.browseMode)
            {
                double small = hub * MinScale;
                double sideGap = this.Token("Space.Sm", 8d);

                // 옆 · 아래 어느 쪽을 바랄지도 카드를 놓을 때와 같은 자리로 셈한다 — 원과, 원 옆 버튼이 닿는 데(PlaceList 의 reach)를 뺀 폭 · 높이다.
                // 버튼이 닿는 거리는 원 안의 글자로 정해지므로 어느 쪽에 놓든 같다.
                this.hubRadius = small;
                this.PlaceHub(new Point(EdgeMargin + small, EdgeMargin + small), small);
                double reach = Math.Max(small, this.hubButtonReach);
                double spaceBelow = area.Height - (2d * EdgeMargin) - small - reach - sideGap - ListChromeHeight;
                double widthBeside = area.Width - (2d * EdgeMargin) - small - reach - sideGap;
                bool preferBeside = spaceBelow < ListMinHeight && widthBeside >= ListReadableWidth;

                this.RingDisc.Visibility = Visibility.Collapsed;
                this.FillCard();

                // 두 자리는 첫 줄부터 잰다 — 앞서 내려 둔 스크롤이 첫 줄을 가리면 자리 판단이 그 위치에 끌려간다. 자리를 정한 뒤, 목록 줄이 앞과
                // 같으면(다시 배치만 했으면) 원래 스크롤 위치로 되돌려 보던 줄이 움직이지 않게 하고, 폴더를 옮겨 줄이 바뀌었으면 맨 위(Back 줄)에서
                // 시작한다. 고른 줄은 가려졌을 때만 RevealSelectionLater 가 보이게 한다.
                ScrollViewer scroller = FindScroller(this.EntryList);
                double savedOffset = scroller != null ? scroller.VerticalOffset : 0d;

                if (scroller != null)
                {
                    scroller.ScrollToTop();
                }

                this.listBesideHub = this.ChooseBrowseSide(area, small, preferBeside);
                this.PlaceBrowse(area, small);

                if (scroller != null && this.rowsUnchanged)
                {
                    scroller.ScrollToVerticalOffset(savedOffset);
                }

                this.RevealSelectionLater();
                return;
            }

            Point center = RadialMenuLayout.ClampCenter(area, this.MenuCenter, outer * scale, EdgeMargin);

            this.listBesideHub = false;
            this.hubRadius = hub * scale;
            this.PlaceDisc(center, (hub + gap + band) * scale);
            this.PlaceHub(center, hub * scale);
            this.DrawRings(center, hub * scale, band * scale, gap * scale);

            // 검색 중에는 고리를 흐리게 둔다 — 조각은 클릭을 받되(바탕으로 넘어가 닫히지 않게) 아무 화면도 열지 않는다.
            this.RingCanvas.Opacity = this.listPurpose == ListPurpose.Search ? SearchingRingOpacity : 1d;
            this.ShowList(center, area);
            this.RevealSelectionLater();
        }

        // 목록의 고른 줄이 표시 영역 밖이면 보이게 스크롤한다 — 다시 배치로 목록 높이가 줄어도 Enter 가 보이지 않는 줄을 열지 않는다.
        // 카드의 새 크기로 배치가 끝난 뒤(Loaded 차례)에 한다.
        private void RevealSelectionLater()
        {
            if (this.ListCard.Visibility != Visibility.Visible || this.EntryList.SelectedItem == null)
            {
                return;
            }

            this.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(this.RevealSelection));
        }

        // 고른 줄이 목록 표시 영역 안에 온전히 보이면 그대로 두고, 가려졌을 때만 WPF 의 ScrollIntoView 로 보이게 한다 — 줄 높이가 달라도,
        // 스타일이 스크롤 단위를 바꿔도 WPF 가 맞춘다. 보이는지는 줄과 표시 영역의 실제 자리로 판단한다. 그 스크롤이 목록을 담은 바깥 스크롤로
        // 번지는 일은 OnEntryListRequestBringIntoView 가 막는다.
        private void RevealSelection()
        {
            int index = this.EntryList.SelectedIndex;

            if (this.ListCard.Visibility != Visibility.Visible || index < 0)
            {
                return;
            }

            ListBoxItem item = this.EntryList.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem;
            ScrollContentPresenter viewport = item != null ? this.ListViewport(item) : null;

            if (item != null && viewport != null && item.ActualHeight > 0d)
            {
                Rect row = this.BoundsOf(item);
                Rect view = this.BoundsOf(viewport);

                if (row.Top >= view.Top - LayoutSlack && row.Bottom <= view.Bottom + LayoutSlack)
                {
                    return;
                }
            }

            // 이 스크롤이 바깥으로 올려 보내는 요청만 막는다 — 미뤄진 스크롤(줄이 아직 안 만들어졌으면 Loaded 차례)까지 덮도록 그보다 늦은
            // ContextIdle 차례에 푼다.
            this.revealingSelection = true;
            this.EntryList.ScrollIntoView(this.EntryList.SelectedItem);
            this.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(this.EndRevealingSelection));
        }

        private void EndRevealingSelection()
        {
            this.revealingSelection = false;
        }

        // 메뉴가 고른 줄을 보이게 하려고 스스로 일으킨 스크롤이, 목록 안의 스크롤 영역을 거쳐 바깥으로 올라가는 요청을 목록에서 멈춘다 — 컨트롤을
        // 바깥 스크롤 안에 넣어도 검색 · ↑↓ 가 바깥 화면을 움직이지 않는다. 보조 기술(UI Automation)이 보낸 요청처럼 그 밖의 요청은 그대로 올라간다.
        private void OnEntryListRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
        {
            if (this.revealingSelection)
            {
                e.Handled = true;
            }
        }

        // 목록 템플릿 안의 스크롤 영역.
        private static ScrollViewer FindScroller(DependencyObject root)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                ScrollViewer found = child as ScrollViewer ?? FindScroller(child);

                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        // 채운 좁은 창 목록을 원 아래와 원 옆에 각각 놓아 실제로 보이는지 잰다(줄 여백 · 스크롤바는 XAML 이 정한 그대로 잰다). 줄은 한 번만
        // 만들고 두 자리에서는 위치와 크기만 바꾼다. 둘 다 보이면 아래가 기본이고, 아래가 몇 줄 안 되며 옆에 이름을 읽을 만한 폭이 남으면 옆이다
        // — 아래가 보이고 옆을 바라지 않으면 옆은 재지 않는다. 한쪽만 보이면 그쪽, 둘 다 모자라면 온전히 들어가는 쪽, 그것도 같으면 더 넓게 보이는 쪽이다.
        private bool ChooseBrowseSide(Size area, double small, bool preferBeside)
        {
            double belowWidth;
            double besideWidth;

            this.listBesideHub = false;
            this.PlaceBrowse(area, small);
            this.UpdateLayout();
            bool belowFits = this.ListShows(area, out belowWidth);
            bool belowShows = belowFits && belowWidth >= ListNameFloor;

            if (belowShows && !preferBeside)
            {
                return false;
            }

            this.listBesideHub = true;
            this.PlaceBrowse(area, small);
            this.UpdateLayout();
            bool besideFits = this.ListShows(area, out besideWidth);
            bool besideShows = besideFits && besideWidth >= ListNameFloor;

            if (belowShows && besideShows)
            {
                return preferBeside;
            }

            if (belowShows != besideShows)
            {
                return besideShows;
            }

            if (belowFits != besideFits)
            {
                return besideFits;
            }

            return besideWidth > belowWidth;
        }

        private void PlaceBrowse(Size area, double small)
        {
            Point hubCenter = this.listBesideHub
                    ? new Point(EdgeMargin + small, EdgeMargin + small)
                    : new Point(area.Width / 2d, EdgeMargin + small);

            this.PlaceHub(hubCenter, small);
            this.PlaceList(hubCenter, area);
        }

        // 목록이 실제로 보여 주는 것 — 줄이 있으면 첫 줄부터 기본으로 골라진 줄까지가 목록의 스크롤 표시 영역과 컨트롤의 겹친 자리 안에 온전히
        // 드는지와 골라진 줄의 이름 칸이 그 자리에서 보이는 폭, 줄이 없으면(검색 결과 없음 · 빈 메뉴) 제목이 컨트롤 안에 드는지와 보이는 폭이다.
        // 화면 노출(IsVisible)이 아니라 배치된 크기와 좌표로 판정한다 — 숨긴 채 배치하거나 호스트 없이 그리는 디자인 타임 미리보기에서도 같다.
        private bool ListShows(Size area, out double width)
        {
            width = 0d;
            Rect control = new Rect(area);

            if (this.EntryList.Items.Count == 0)
            {
                Rect title = this.BoundsOf(this.ListTitle);
                width = Math.Max(0d, Math.Min(title.Right, control.Right) - Math.Max(title.Left, control.Left));
                return title.Height > 0d && title.Top >= control.Top - LayoutSlack && title.Bottom <= control.Bottom + LayoutSlack;
            }

            ListBoxItem first = this.EntryList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
            ListBoxItem chosen = this.EntryList.ItemContainerGenerator.ContainerFromIndex(Math.Max(0, this.EntryList.SelectedIndex)) as ListBoxItem;
            Grid row = chosen != null ? chosen.Content as Grid : null;

            if (first == null || row == null || chosen.ActualHeight <= 0d)
            {
                return false;
            }

            ScrollContentPresenter viewport = this.ListViewport(first);
            Rect view = viewport != null ? this.BoundsOf(viewport) : control;
            view.Intersect(control);

            if (view.IsEmpty)
            {
                return false;
            }

            double nameLeft = row.TranslatePoint(new Point(row.ColumnDefinitions[0].ActualWidth, 0d), this).X;
            width = Math.Max(0d, Math.Min(nameLeft + row.ColumnDefinitions[1].ActualWidth, view.Right) - nameLeft);

            return this.BoundsOf(first).Top >= view.Top - LayoutSlack && this.BoundsOf(chosen).Bottom <= view.Bottom + LayoutSlack;
        }

        private Rect BoundsOf(FrameworkElement element)
        {
            return new Rect(element.TranslatePoint(new Point(0d, 0d), this), new Size(element.ActualWidth, element.ActualHeight));
        }

        // 줄을 담는 목록의 스크롤 표시 영역 — 줄에서 목록까지 올라가며 찾는다.
        private ScrollContentPresenter ListViewport(DependencyObject start)
        {
            DependencyObject current = start;

            while (current != null && !ReferenceEquals(current, this.EntryList))
            {
                ScrollContentPresenter presenter = current as ScrollContentPresenter;

                if (presenter != null)
                {
                    return presenter;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        // 안쪽 고리 밑 원판 — 안쪽 고리의 바깥 반지름만 한 원이다. 메뉴가 비면 숨긴다(좁은 창 목록에서는 LayoutAll 이 숨긴다).
        private void PlaceDisc(Point center, double radius)
        {
            this.RingDisc.Visibility = this.allNodes.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            this.RingDisc.Width = radius * 2d;
            this.RingDisc.Height = radius * 2d;
            Canvas.SetLeft(this.RingDisc, center.X - radius);
            Canvas.SetTop(this.RingDisc, center.Y - radius);
        }

        // 가운데 원 — 고리에서 펼친 폴더가 있으면 마지막으로 펼친 폴더의 위 단계와 "› 그 폴더" 두 줄이다(포인터가 바탕이나 바깥 조각으로
        // 옮겨도 고리가 그대로이므로 유지된다). 펼친 폴더가 없거나 검색 · More · 좁은 창 목록이면 지금 위치 이름과 검색 안내다.
        private void PlaceHub(Point center, double radius)
        {
            this.HubHost.Visibility = Visibility.Visible;
            this.HubHost.Width = radius * 2d;
            this.HubHost.Height = radius * 2d;
            Canvas.SetLeft(this.HubHost, center.X - radius);
            Canvas.SetTop(this.HubHost, center.Y - radius);

            MenuNode place = this.centerNode ?? this.autoRoot;
            MenuNode expanded = this.browseMode || this.listPurpose != ListPurpose.None ? null : (this.selection[1] ?? this.selection[0]);
            MenuNode above = expanded != null ? expanded.Parent : null;
            bool showPath = expanded != null;

            this.HubParent.MaxWidth = radius * 1.6d;
            this.HubParent.Text = above != null ? above.Text : string.Empty;
            this.HubParent.Visibility = showPath && this.HubParent.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            this.HubTitle.MaxWidth = radius * 1.6d;
            this.HubTitle.Margin = new Thickness(0d, this.HubParent.Visibility == Visibility.Visible ? 0d : 4d, 0d, 2d);
            this.HubTitle.Text = showPath
                    ? "› " + expanded.Text
                    : (this.allNodes.Count == 0 ? this.EmptyText : (place != null ? place.Text : string.Empty));
            this.HubTitle.Visibility = this.HubTitle.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            this.SearchBox.Width = radius * 1.5d;
            this.SearchHintText.MaxWidth = radius * 1.5d;
            this.SearchHintText.Visibility = this.SearchBox.Text.Length == 0 && !showPath ? Visibility.Visible : Visibility.Collapsed;
            this.PlaceHubButton(center, radius);
        }

        // 가운데 원 옆 버튼 — 오른쪽 아래 45도 방향. 고리 위에서는 중심을 원의 가장자리에, 좁은 창 목록에서는 원 바깥에 맞닿게 두고(원 오른쪽 ·
        // 아래에 놓이는 목록 카드는 원에서 Space.Sm 떨어지므로 가리지 않는다), 버튼 원이 가운데 원 안 검색 칸의 실제 자리에서 LayoutSlack 넘게 떨어질
        // 때까지 대각선 바깥으로 민다 — 검색 칸을 누를 자리를 가리지 않는다.
        private void PlaceHubButton(Point center, double radius)
        {
            bool shown = this.HubButtonText.Text.Length > 0;
            double size = this.Token("Size.RadialHubButton", 22d);
            double distance = this.browseMode ? radius + (size / 2d) : radius;

            this.HubButton.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;

            if (shown)
            {
                Rect search = this.SearchBoxBounds(center, radius);

                for (int step = 0; step < HubButtonPushLimit && CircleNearRect(center, distance, size / 2d, search); step++)
                {
                    distance += 1d;
                }
            }

            double offset = distance * Math.Sqrt(0.5d);
            this.hubButtonReach = shown ? offset + (size / 2d) : 0d;
            Canvas.SetLeft(this.HubButton, center.X + offset - (size / 2d));
            Canvas.SetTop(this.HubButton, center.Y + offset - (size / 2d));
        }

        // 가운데 원 안 검색 칸의 자리(컨트롤 좌표) — 방금 크기를 정한 가운데 원을 재기만 하고(배치는 캔버스가 한다) 크기로 셈한다. 원 안의
        // 글자 묶음(HubStack)은 원 가운데에 세로로 놓이고, 검색 칸은 그 묶음의 마지막 칸(SearchBox 를 담은 Grid)에 가로 가운데로 놓인다.
        private Rect SearchBoxBounds(Point center, double radius)
        {
            this.HubHost.Measure(new Size(radius * 2d, radius * 2d));

            double top = center.Y - (this.HubStack.DesiredSize.Height / 2d);

            foreach (UIElement child in this.HubStack.Children)
            {
                if (ReferenceEquals(child, this.SearchBox.Parent))
                {
                    break;
                }

                top += child.DesiredSize.Height;
            }

            double width = Math.Max(this.SearchBox.Width, this.SearchBox.MinWidth);
            return new Rect(center.X - (width / 2d), top, width, this.SearchBox.DesiredSize.Height);
        }

        // 대각선 거리 distance 에 놓은 반지름 buttonRadius 의 원이 사각형에서 LayoutSlack 이내로 붙거나 겹치는지.
        private static bool CircleNearRect(Point center, double distance, double buttonRadius, Rect rect)
        {
            double offset = distance * Math.Sqrt(0.5d);
            double x = center.X + offset;
            double y = center.Y + offset;
            double nearestX = Math.Max(rect.Left, Math.Min(x, rect.Right));
            double nearestY = Math.Max(rect.Top, Math.Min(y, rect.Bottom));
            double dx = x - nearestX;
            double dy = y - nearestY;

            return Math.Sqrt((dx * dx) + (dy * dy)) < buttonRadius + LayoutSlack;
        }

        private void OnHubButtonClick(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            EventHandler handler = this.HubButtonClick;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        // 고리 셋 — 안쪽은 원 전체를 똑같이 나누고, 바깥 고리는 고른 폴더의 방향으로만 펼친다.
        private void DrawRings(Point center, double hub, double band, double gap)
        {
            List<MenuNode> items = this.TopItems();
            double inner = hub + gap;
            int count = VisibleCount(items);
            double step = RadialMenuLayout.FirstRingStep(count);
            double parentMid = this.DrawRing(0, items, center, inner, inner + band, -step / 2d, step);

            for (int ring = 1; ring < RingCount; ring++)
            {
                MenuNode parent = this.selection[ring - 1];

                if (parent == null || parent.Children.Count == 0 || double.IsNaN(parentMid))
                {
                    break;
                }

                inner += band + gap;
                List<MenuNode> children = parent.Children;
                int childCount = VisibleCount(children);
                double childStep = RadialMenuLayout.OuterRingStep(childCount, this.Token("Size.RadialStep", 36d));
                parentMid = this.DrawRing(
                        ring, children, center, inner, inner + band, parentMid - (childCount * childStep / 2d), childStep);
            }
        }

        private static int VisibleCount(List<MenuNode> items)
        {
            return Math.Min(items.Count, MaxRingItems);
        }

        // 고리 하나를 그리고, 그 고리에서 고른 폴더(없으면 NaN)의 가운데 각도를 돌려준다 — 다음 고리가 그 방향으로 펼쳐진다.
        private double DrawRing(int ring, List<MenuNode> items, Point center, double inner, double outer, double start, double step)
        {
            int visible = VisibleCount(items);
            bool overflow = items.Count > MaxRingItems;
            double selectedMid = double.NaN;
            MenuNode chosen = ring < this.selection.Length ? this.selection[ring] : null;

            for (int i = 0; i < visible; i++)
            {
                double a1 = start + (i * step);
                bool isMore = overflow && i == visible - 1;
                MenuNode node = isMore ? null : items[i];
                bool isChosen = !isMore && chosen != null && ReferenceEquals(node, chosen);

                if (isMore && chosen != null && items.IndexOf(chosen) >= visible - 1)
                {
                    isChosen = true;
                }

                this.AddSegment(ring, node, isMore, isChosen, items, center, inner, outer, a1, step);

                if (isChosen)
                {
                    selectedMid = a1 + (step / 2d);
                }
            }

            return selectedMid;
        }

        private void AddSegment(
                int ring, MenuNode node, bool isMore, bool isChosen, List<MenuNode> siblings,
                Point center, double inner, double outer, double start, double sweep)
        {
            Path segment = new Path();
            segment.Data = RadialMenuLayout.Sector(center, inner, outer, start, sweep);
            segment.Stroke = this.TokenBrush("Brush.Border");
            segment.StrokeThickness = 1d;
            segment.Cursor = Cursors.Hand;
            segment.Fill = this.SegmentFill(ring, isChosen);
            segment.Tag = new SegmentInfo(ring, node, isMore, isChosen, siblings);
            segment.MouseEnter += this.OnSegmentMouseEnter;
            segment.MouseLeave += this.OnSegmentMouseLeave;
            segment.MouseLeftButtonUp += this.OnSegmentMouseUp;
            this.RingCanvas.Children.Add(segment);

            string text = isMore
                    ? "More (" + (siblings.Count - MaxRingItems + 1).ToString(CultureInfo.InvariantCulture) + ")"
                    : node.Text;
            string glyph = isMore ? MoreGlyph : (node.Openable && node.Children.Count == 0 ? string.Empty : node.Glyph);
            double mid = start + (sweep / 2d);
            double radius = (inner + outer) / 2d;
            double arc = Math.Min(sweep, 359d) * Math.PI / 180d * radius;
            double widest = Math.Min(arc * 0.88d, (outer - inner) * 1.7d);
            StackPanel label = this.AddLabel(text, glyph, ring == 0 || isChosen, isChosen);
            double pixel = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double inset = this.Token("Size.RadialLabelInset", 5d);
            double tightInset = Math.Min(inset, this.Token("Size.RadialLabelInsetMin", 3d));
            double width;
            Point at;
            bool whole;
            bool placed = FitLabel(
                    label, center, radius, sweep >= 359.99d ? 0d : mid, widest, pixel, inner, outer, start, sweep, inset, tightInset,
                    out width, out at, out whole);

            if (!whole)
            {
                this.AttachNameTip(segment, text);
            }

            if (!placed)
            {
                label.Visibility = Visibility.Collapsed;
                return;
            }

            // 왼쪽 끝도 장치 픽셀에 맞춘다 — 레이아웃 반올림이 두 끝을 따로 맞추면 잰 폭이 한 픽셀 줄어 낱말이 쪼개질 수 있다.
            Canvas.SetLeft(label, Math.Round((at.X - (width / 2d)) * pixel) / pixel);
            Canvas.SetTop(label, at.Y - (label.DesiredSize.Height / 2d));
        }

        // 조각 글자 — 아이콘(있으면)과 이름. 이름은 두 줄까지 줄을 바꾸고 그다음 말줄임한다(두 줄 높이는 같은 글꼴로 한 줄을 재서 정한다).
        // 상속 글꼴이 정해지도록 캔버스에 먼저 넣고 잰다.
        private StackPanel AddLabel(string text, string glyph, bool emphasis, bool onAccent)
        {
            StackPanel label = new StackPanel();
            label.IsHitTestVisible = false;
            Brush foreground = onAccent ? this.TokenBrush("Brush.OnAccent") : this.TokenBrush("Brush.TextPrimary");

            if (glyph.Length > 0)
            {
                TextBlock icon = new TextBlock();
                icon.Text = glyph;
                icon.FontFamily = this.TryFindResource("Font.Family.Icon") as FontFamily;
                icon.FontSize = this.Token("Font.Size.Icon", 11d) + 4d;
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                icon.Foreground = foreground;
                TextOptions.SetTextRenderingMode(icon, TextRenderingMode.Grayscale);
                label.Children.Add(icon);
            }

            LabelText caption = new LabelText();
            caption.Text = "Ag";
            caption.FontSize = this.Token("Font.Size.Body", 12d);
            caption.FontWeight = this.TokenWeight(emphasis ? "Font.Weight.Emphasis" : "Font.Weight.Body");
            caption.TextAlignment = TextAlignment.Center;
            caption.TextWrapping = TextWrapping.Wrap;
            caption.TextTrimming = TextTrimming.CharacterEllipsis;
            caption.Margin = new Thickness(0d, glyph.Length > 0 ? 3d : 0d, 0d, 0d);
            caption.Foreground = foreground;
            label.Children.Add(caption);
            this.RingCanvas.Children.Add(label);

            caption.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            caption.MaxHeight = ((caption.DesiredSize.Height - caption.Margin.Top) * 2d) + LayoutSlack;
            caption.Text = text;
            return label;
        }

        // 글자 칸의 폭과 자리 — 아래 모양을 차례로 시도해, 넓은 폭부터 줄여 가며 가운데 반지름과 그 안팎 몇 DIP 자리(labelShifts)에서 보이는
        // 아이콘 · 이름이 각각 실제로 차지하는 사각형의 둘레가 조각(두 반지름 · 두 각도 사이) 안에 드는 첫 모양 · 폭 · 자리다. 좁아지면 이름이 두 줄로
        // 넘어가 높이가 늘므로 폭마다 다시 잰다. 후보 폭은 장치 픽셀(pixel = DIP 당 픽셀)에 맞춰 내림한다 — 화면에 그릴 폭과 잰 폭이 같다.
        // ① 아이콘 + 이름 두 줄 ② 이름 두 줄 — 두 줄 모양은 후보 폭마다 이름 칸 자신을 재어 낱말이 쪼개지는 폭과 그보다 좁은 폭을 버린다
        // (LabelText.BreaksWord). ③ 이름 한 줄(줄을 바꾸지 않고 말줄임) ④ 아이콘만.
        // 먼저 이름이 다 보이는 모양만 ① ② ③ 순서로 경계 여유 inset 으로 찾고(아이콘을 넣으면 이름이 잘리는 조각은 아이콘을 뺀다), 없으면 여유를
        // tightInset 까지 줄인 자리에서 고른다(고리가 줄어든 작은 창에서도 이름을 먼저 다 보인다) — 줄인 여유의 후보는 같은 찾기에서 폭마다 한 번 잰
        // 글자로 함께 판정해 모아 두고, inset 으로 드는 모양이 하나도 없을 때 그 가운데 앞 모양의 가장 넓은 폭을 쓴다. 그래도 없으면 잘리더라도
        // 드는 모양을 여유 inset 으로 ① ② ③ ④ 순서로 찾는다. whole 은 이름이 다 보이는지다 — 이름 칸이 좁아질수록 넘치는 정도가 커지므로 앞의
        // 찾기에서 고른 모양만 참이다. 어느 모양도 들지 않으면 false 다 — 부르는 쪽이 글자 칸을 숨겨 조각 밖으로 그리지 않는다.
        private static bool FitLabel(
                StackPanel label, Point center, double radius, double angle, double widest, double pixel,
                double inner, double outer, double start, double sweep, double inset, double tightInset,
                out double width, out Point at, out bool whole)
        {
            LabelText caption = (LabelText)label.Children[label.Children.Count - 1];
            UIElement icon = label.Children.Count > 1 ? label.Children[0] : null;
            Thickness captionMargin = caption.Margin;
            double twoLines = caption.MaxHeight;
            double oneLine = ((twoLines - LayoutSlack) / 2d) + LayoutSlack;
            int tightShape = -1;
            double tightWidth = double.NaN;
            Point tightAt = new Point();
            double shapeTightWidth;
            Point shapeTightAt;

            for (int shape = 0; shape < 3; shape++)
            {
                if (!ApplyShape(caption, icon, shape, captionMargin, oneLine, twoLines))
                {
                    continue;
                }

                if (TryFitLabel(
                        label, caption, shape <= 1, true, center, radius, angle, widest, pixel, inner, outer, start, sweep,
                        inset, tightShape < 0 ? tightInset : inset, out width, out at, out shapeTightWidth, out shapeTightAt))
                {
                    whole = true;
                    return true;
                }

                if (tightShape < 0 && !double.IsNaN(shapeTightWidth))
                {
                    tightShape = shape;
                    tightWidth = shapeTightWidth;
                    tightAt = shapeTightAt;
                }
            }

            if (tightShape >= 0)
            {
                ApplyShape(caption, icon, tightShape, captionMargin, oneLine, twoLines);
                label.Width = tightWidth;
                label.Measure(new Size(tightWidth, double.PositiveInfinity));
                width = tightWidth;
                at = tightAt;
                whole = true;
                return true;
            }

            for (int shape = 0; shape < 4; shape++)
            {
                if (!ApplyShape(caption, icon, shape, captionMargin, oneLine, twoLines))
                {
                    continue;
                }

                if (TryFitLabel(
                        label, caption, shape <= 1, false, center, radius, angle, widest, pixel, inner, outer, start, sweep,
                        inset, inset, out width, out at, out shapeTightWidth, out shapeTightAt))
                {
                    whole = false;
                    return true;
                }
            }

            width = widest;
            at = RadialMenuLayout.PointAt(center, radius, angle);
            whole = false;
            return false;
        }

        // 모양 번호(① 0 · ② 1 · ③ 2 · ④ 3)대로 아이콘 · 이름 칸을 놓는다 — 아이콘이 필요한 모양인데 아이콘이 없으면 false 다.
        private static bool ApplyShape(
                LabelText caption, UIElement icon, int shape, Thickness captionMargin, double oneLine, double twoLines)
        {
            bool withIcon = shape == 0 || shape == 3;

            if (withIcon && icon == null)
            {
                return false;
            }

            if (icon != null)
            {
                icon.Visibility = withIcon ? Visibility.Visible : Visibility.Collapsed;
            }

            caption.Visibility = shape == 3 ? Visibility.Collapsed : Visibility.Visible;
            caption.Margin = withIcon ? captionMargin : new Thickness(0d);
            caption.MaxHeight = shape == 2 ? oneLine : twoLines;
            caption.TextWrapping = shape == 2 ? TextWrapping.NoWrap : TextWrapping.Wrap;
            return true;
        }

        // 한 모양의 폭 · 자리 찾기 — 넓은 폭부터 여유 inset 으로 드는 첫 폭 · 자리면 true 다. keepWords 면 낱말이 쪼개지는 폭에서, requireWhole 이면
        // 이름이 넘치는 폭에서 멈춘다(그보다 좁은 폭도 같다). requireWhole 이면 멈추기 전에 LabelWidthStep 씩 건너뛴 직전 폭과의 사이를 장치 픽셀
        // 하나씩 재 본다 — 그 사이에서만 이름이 다 들어가는 폭이 있을 수 있다. tightInset 이 inset 보다 작으면 같은 측정으로 그 여유에 드는 첫(가장 넓은) 폭 · 자리를
        // tightWidth · tightAt 에 남긴다(없으면 tightWidth 는 NaN).
        private static bool TryFitLabel(
                StackPanel label, LabelText caption, bool keepWords, bool requireWhole, Point center, double radius, double angle,
                double widest, double pixel, double inner, double outer, double start, double sweep, double inset, double tightInset,
                out double width, out Point at, out double tightWidth, out Point tightAt)
        {
            double floor = Math.Min(widest, LabelMinWidth);
            double previous = double.NaN;
            tightWidth = double.NaN;
            tightAt = new Point();

            for (width = widest; ; width -= LabelWidthStep)
            {
                width = Math.Floor((Math.Max(width, floor) * pixel) + LayoutEpsilon) / pixel;

                if (StopsAt(caption, keepWords, requireWhole, width))
                {
                    if (requireWhole && !double.IsNaN(previous))
                    {
                        int from = (int)Math.Round(previous * pixel) - 1;
                        int to = (int)Math.Round(width * pixel) + 1;

                        for (int device = from; device >= to; device--)
                        {
                            double between = device / pixel;

                            if (StopsAt(caption, keepWords, requireWhole, between))
                            {
                                break;
                            }

                            if (TryWidth(
                                    label, between, center, radius, angle, inner, outer, start, sweep, inset, tightInset,
                                    out at, ref tightWidth, ref tightAt))
                            {
                                width = between;
                                return true;
                            }
                        }
                    }

                    at = RadialMenuLayout.PointAt(center, radius, angle);
                    return false;
                }

                if (TryWidth(
                        label, width, center, radius, angle, inner, outer, start, sweep, inset, tightInset,
                        out at, ref tightWidth, ref tightAt))
                {
                    return true;
                }

                if (width <= floor)
                {
                    at = RadialMenuLayout.PointAt(center, radius, angle);
                    return false;
                }

                previous = width;
            }
        }

        // 이 폭에서 찾기를 멈추는지 — keepWords 면 낱말이 쪼개질 때, requireWhole 이면 이름이 넘칠 때다. 이름 칸이 숨은 모양(④)은 멈추지 않는다.
        private static bool StopsAt(LabelText caption, bool keepWords, bool requireWhole, double width)
        {
            return caption.Visibility == Visibility.Visible
                && ((keepWords && caption.BreaksWord(width)) || (requireWhole && caption.Overflows(width)));
        }

        // 글자 칸을 이 폭으로 재고 labelShifts 자리 가운데 여유 inset 으로 드는 첫 자리를 찾는다 — 들면 true · at 이다. 들지 않고 tightInset 이
        // inset 보다 작으며 아직 기록이 없으면 같은 측정으로 그 여유에 드는 첫 자리를 tightWidth · tightAt 에 남긴다.
        private static bool TryWidth(
                StackPanel label, double width, Point center, double radius, double angle, double inner, double outer,
                double start, double sweep, double inset, double tightInset, out Point at, ref double tightWidth, ref Point tightAt)
        {
            label.Width = width;
            label.Measure(new Size(width, double.PositiveInfinity));

            foreach (double shift in labelShifts)
            {
                at = RadialMenuLayout.PointAt(center, radius + shift, angle);

                if (ChildrenInsideSector(label, at, center, inner, outer, start, sweep, inset))
                {
                    return true;
                }
            }

            if (tightInset < inset && double.IsNaN(tightWidth))
            {
                foreach (double shift in labelShifts)
                {
                    Point probe = RadialMenuLayout.PointAt(center, radius + shift, angle);

                    if (ChildrenInsideSector(label, probe, center, inner, outer, start, sweep, tightInset))
                    {
                        tightWidth = width;
                        tightAt = probe;
                        break;
                    }
                }
            }

            at = RadialMenuLayout.PointAt(center, radius, angle);
            return false;
        }

        // 잰 글자 칸을 at 에 가운데 맞춰 놓았을 때 아이콘 · 이름 칸이 각각 차지하는 사각형(위쪽 여백 제외)이 모두 조각 안에 드는지.
        private static bool ChildrenInsideSector(
                StackPanel label, Point at, Point center, double inner, double outer, double start, double sweep, double inset)
        {
            double top = at.Y - (label.DesiredSize.Height / 2d);

            foreach (FrameworkElement child in label.Children)
            {
                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                double used = child.DesiredSize.Width;
                double height = child.DesiredSize.Height - child.Margin.Top - child.Margin.Bottom;
                Rect box = new Rect(at.X - (used / 2d), top + child.Margin.Top, used, Math.Max(0d, height));
                top += child.DesiredSize.Height;

                if (!BoxInsideSector(box, center, inner, outer, start, sweep, inset))
                {
                    return false;
                }
            }

            return true;
        }

        // 사각형 둘레(각 변의 네 등분점)가 모두 조각 안에 드는지 — 반지름은 두 고리 경계에서, 각도는 조각의 두 변에서 inset(토큰
        // Size.RadialLabelInset, DIP)만큼 안쪽이다. 각도는 RadialMenuLayout.PointAt 과 같이 위쪽이 0도이고 시계 방향이다.
        private static bool BoxInsideSector(Rect box, Point center, double inner, double outer, double start, double sweep, double inset)
        {
            Point[] corners = { box.TopLeft, box.TopRight, box.BottomRight, box.BottomLeft };

            for (int side = 0; side < corners.Length; side++)
            {
                Point from = corners[side];
                Point to = corners[(side + 1) % corners.Length];

                for (int step = 0; step < 4; step++)
                {
                    double t = step / 4d;
                    Point probe = new Point(from.X + ((to.X - from.X) * t), from.Y + ((to.Y - from.Y) * t));

                    if (!PointInsideSector(probe, center, inner, outer, start, sweep, inset))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static bool PointInsideSector(
                Point probe, Point center, double inner, double outer, double start, double sweep, double inset)
        {
            double dx = probe.X - center.X;
            double dy = probe.Y - center.Y;
            double radius = Math.Sqrt((dx * dx) + (dy * dy));

            if (radius < inner + inset || radius > outer - inset)
            {
                return false;
            }

            if (sweep >= 359.99d)
            {
                return true;
            }

            double degrees = (Math.Atan2(dy, dx) * 180d / Math.PI) + 90d;
            double offset = (((degrees - start) % 360d) + 360d) % 360d;
            double angleInset = inset / radius * 180d / Math.PI;

            return offset >= angleInset && offset <= sweep - angleInset;
        }

        private Brush SegmentFill(int ring, bool isChosen)
        {
            if (isChosen)
            {
                return ring == 0 ? this.TokenBrush("Brush.Accent") : this.TokenBrush("Brush.AccentHover");
            }

            return ring == 1 ? this.TokenBrush("Brush.SurfaceAlt") : this.TokenBrush("Brush.Surface");
        }

        // ===== 고리 입력 =====

        // 가리키면 바로 칠한다. 안쪽 두 고리에서 아직 펼치지 않은 자식 있는 조각이면 그 위에 Duration.RadialExpandDelay 만큼 머물렀을 때
        // 그 방향으로 다음 고리를 펼친다 — 바깥 고리로 비스듬히 지나가는 조각은 펼치지 않는다. 검색 중에는 펼치지도 칠하지도 않는다.
        private void OnSegmentMouseEnter(object sender, MouseEventArgs e)
        {
            Path segment = (Path)sender;
            SegmentInfo info = (SegmentInfo)segment.Tag;

            if (this.listPurpose == ListPurpose.Search)
            {
                return;
            }

            if (!info.IsChosen)
            {
                segment.Fill = this.TokenBrush("Brush.SelectedBackground");
            }

            if (info.Node != null && info.Node.Children.Count > 0
                    && info.Ring < this.selection.Length && !info.IsChosen)
            {
                this.ScheduleExpand(info);
            }
        }

        private void OnSegmentMouseLeave(object sender, MouseEventArgs e)
        {
            Path segment = (Path)sender;
            SegmentInfo info = (SegmentInfo)segment.Tag;

            segment.Fill = this.SegmentFill(info.Ring, info.IsChosen);

            if (ReferenceEquals(this.pendingExpand, info))
            {
                this.CancelExpand();
            }
        }

        // 펼침 예약은 컨트롤에 하나다 — 다른 조각으로 옮기면 그 조각에서 다시 센다.
        private void ScheduleExpand(SegmentInfo info)
        {
            this.expandTimer.Stop();
            this.pendingExpand = info;
            this.expandTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(0d, this.Token("Duration.RadialExpandDelay", 200d)));
            this.expandTimer.Start();
        }

        // 누름 · Enter · 검색 시작 · 다시 배치 · 숨김 · 내려감은 기다리던 펼침을 버린다.
        private void CancelExpand()
        {
            this.expandTimer.Stop();
            this.pendingExpand = null;
        }

        // 머문 시간이 지나면 포인터가 아직 같은 조각(같은 고리의 같은 항목) 위에 있을 때만 펼친다 — 그 사이 목록 카드 · 가운데 원 옆 버튼으로
        // 가려졌거나 다른 조각으로 옮겼으면 펼치지 않는다.
        private void OnExpandTimerTick(object sender, EventArgs e)
        {
            SegmentInfo info = this.pendingExpand;
            this.CancelExpand();

            if (info == null || this.listPurpose == ListPurpose.Search)
            {
                return;
            }

            SegmentInfo pointed = this.SegmentUnderPointer();

            if (pointed == null || pointed.Ring != info.Ring || !ReferenceEquals(pointed.Node, info.Node) || pointed.IsChosen)
            {
                return;
            }

            this.selection[info.Ring] = info.Node;
            this.ClearSelection(info.Ring + 1);
            this.RequestLayout();
        }

        // 이름이 다 보이지 않는 조각(… · 아이콘만 · 글자 없음)에 전체 이름 툴팁을 붙인다. 닫을 수 있게 ToolTip 개체로 붙인다 — 툴팁 값을
        // null 로 바꾸는 것으로는 열린 툴팁이 닫히지 않는다.
        private void AttachNameTip(Path segment, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            ToolTip tip = new ToolTip();
            tip.Content = text;
            segment.ToolTip = tip;
            segment.ToolTipOpening += this.OnSegmentToolTipOpening;
        }

        // 검색 중이거나 이미 고리에서 빠진 조각이면 열기 직전에 막는다 — 글자를 친 직후(다시 그리기 전)에 뜨려던 툴팁도 뒤늦게 뜨지 않는다.
        private void OnSegmentToolTipOpening(object sender, ToolTipEventArgs e)
        {
            if (this.listPurpose == ListPurpose.Search
                    || !ReferenceEquals(VisualTreeHelper.GetParent((DependencyObject)sender), this.RingCanvas))
            {
                e.Handled = true;
            }
        }

        // 열린 조각 툴팁을 닫는다 — 검색을 시작할 때와 고리를 다시 그리기 전. 다시 그린 뒤 포인터 아래의 새 조각은 WPF 가 포인터 자리를 다시
        // 맞추면서 툴팁을 띄운다.
        private void CloseSegmentToolTips()
        {
            foreach (UIElement child in this.RingCanvas.Children)
            {
                Path segment = child as Path;
                ToolTip tip = segment != null ? segment.ToolTip as ToolTip : null;

                if (tip != null && tip.IsOpen)
                {
                    tip.IsOpen = false;
                }
            }
        }

        // 조각 위 클릭은 늘 조각이 받는다(바탕으로 넘어가 메뉴가 닫히지 않는다). 검색 중에는 아무 일도 하지 않는다.
        private void OnSegmentMouseUp(object sender, MouseButtonEventArgs e)
        {
            SegmentInfo info = (SegmentInfo)((Path)sender).Tag;
            e.Handled = true;

            if (this.listPurpose == ListPurpose.Search)
            {
                return;
            }

            this.SegmentAction(info);
        }

        // 조각 하나의 동작 — 클릭과 Enter 가 같이 쓴다. More 조각은 나머지 목록을 띄우고, 그 밖은 Choose 다.
        private void SegmentAction(SegmentInfo info)
        {
            this.CancelExpand();

            if (info.IsMore)
            {
                this.OpenMore(info.Siblings);
                return;
            }

            this.Choose(info.Node, info.Ring);
        }

        // 지금 포인터 아래의 조각 — 마지막으로 들어간 조각이 아니라 Enter 를 누른 순간의 위치로 찾는다(고리를 다시 그린 뒤 포인터가
        // 다른 조각 위에 있거나 고리 밖에 있으면 그 결과를 따른다). 마우스 입력과 같은 판정(InputHitTest)을 컨트롤 전체에서 하므로 조각 위
        // 글자는 건너뛰고, 조각 위에 걸친 가운데 원 옆 버튼 · 목록 카드처럼 더 위에 있는 요소가 맞으면 조각이 아니다.
        private SegmentInfo SegmentUnderPointer()
        {
            if (!this.IsMouseOver)
            {
                return null;
            }

            DependencyObject current = this.InputHitTest(Mouse.GetPosition(this)) as DependencyObject;

            while (current != null && !ReferenceEquals(current, this))
            {
                Path segment = current as Path;

                if (segment != null && segment.Tag is SegmentInfo)
                {
                    return (SegmentInfo)segment.Tag;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        // 항목을 고른다 — 자식이 아직 안 보이는 자리(셋째 고리)의 항목은 한 단계 안으로 들어가 자식을 보이고, 자식이 보이는 자리에서는
        // 열 수 있으면 연다. 화면이면서 자식도 있는 항목은 한 번 눌러 자식을 보이고, 고리 안쪽으로 들어온 뒤 다시 누르면 열린다.
        private void Choose(MenuNode node, int ring)
        {
            if (node == null)
            {
                return;
            }

            bool childrenHidden = ring >= RingCount - 1;

            if (node.Openable && !(childrenHidden && node.Children.Count > 0))
            {
                this.Activate(node);
                return;
            }

            if (node.Children.Count == 0)
            {
                return;
            }

            if (childrenHidden)
            {
                this.centerNode = this.selection[0];
                this.selection[0] = this.selection[1];
                this.selection[1] = node;
            }
            else
            {
                this.selection[ring] = node;
                this.ClearSelection(ring + 1);
            }

            this.RequestLayout();
        }

        private void OnHubMouseUp(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            this.GoUp();
        }

        // 한 단계 위로 — 들어간 폴더가 가운데에서 빠지고 고른 자리가 한 칸씩 안쪽으로 옮겨진다.
        private bool GoUp()
        {
            if (this.centerNode == null || ReferenceEquals(this.centerNode, this.autoRoot))
            {
                return false;
            }

            MenuNode leaving = this.centerNode;
            MenuNode parent = leaving.Parent;
            this.centerNode = ReferenceEquals(parent, this.autoRoot) ? null : parent;
            this.selection[1] = this.selection[0];
            this.selection[0] = leaving;
            this.RequestLayout();
            return true;
        }

        private void OnScrimMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            this.RaiseCloseRequested();
        }

        private void Activate(MenuNode node)
        {
            this.SelectedValue = node.Value;
            this.SelectedItem = node.Row;

            EventHandler handler = this.ItemActivate;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void RaiseCloseRequested()
        {
            EventHandler handler = this.CloseRequested;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        // ===== 목록 카드(검색 · More · 좁은 창) =====

        private void OpenMore(List<MenuNode> siblings)
        {
            this.moreNodes = siblings.GetRange(MaxRingItems - 1, siblings.Count - MaxRingItems + 1);
            this.moreTitle = "More";
            this.insideTrail.Clear();
            this.listPurpose = ListPurpose.More;
            this.RequestLayout();
        }

        private void ShowList(Point center, Size area)
        {
            if (this.FillCard())
            {
                this.PlaceList(center, area);
            }
        }

        // 목록 카드의 내용(제목 · 줄) — 검색 결과 · More · 그 안 · 좁은 창 목록. 보일 목록이 없으면 카드를 접고 false 다.
        private bool FillCard()
        {
            List<MenuNode> entries;
            string title;
            bool withBack = false;
            MenuNode openRow = null;

            if (this.listPurpose == ListPurpose.Search)
            {
                string query = this.SearchBox.Text.Trim();
                entries = this.SearchMatches(query);
                title = (entries.Count == 0 ? "No matches for “" : "Results for “") + query + "”";
            }
            else if (this.listPurpose == ListPurpose.More)
            {
                entries = this.moreNodes;
                title = this.moreTitle;
            }
            else if (this.listPurpose == ListPurpose.Inside && this.insideTrail.Count > 0)
            {
                // More 에서 들어간 화면(자식이 있는 화면)의 안 — 맨 위 Open 줄로 그 화면 자신을 연다.
                MenuNode inside = this.insideTrail.Peek();
                entries = inside.Children;
                title = inside.Text;
                withBack = true;
                openRow = inside.Openable ? inside : null;
            }
            else if (this.browseMode)
            {
                // 좁은 창의 목록은 고리의 지금 위치(들어간 폴더)와 따로 최상위부터 센다 — Back 으로 늘 최상위까지 돌아온다.
                MenuNode place = this.browseNode ?? this.autoRoot;
                entries = this.browseNode != null ? this.browseNode.Children : this.BrowseTopItems();
                title = place != null ? place.Text : (this.allNodes.Count == 0 ? this.EmptyText : string.Empty);
                withBack = this.browseNode != null;
                openRow = this.browseNode != null && this.browseNode.Openable ? this.browseNode : null;
            }
            else
            {
                // 목록을 닫으면 줄도 비운다 — 같은 목록을 다시 열 때(More 를 Esc 로 닫았다 다시 열기 등) 앞서 고른 줄을 이어받지 않고 첫 줄에서 시작한다.
                this.ListCard.Visibility = Visibility.Collapsed;
                this.EntryList.Items.Clear();
                return false;
            }

            this.FillList(entries, withBack, openRow);
            this.ListTitle.Text = title;
            return true;
        }

        // 채운 카드의 자리와 크기만 정한다 — 줄은 다시 만들지 않는다.
        private void PlaceList(Point center, Size area)
        {
            // 카드는 가운데 원(검색 칸)을 가리지 않는다 — 고리 위에서는 원 아래(아래 자리가 위보다 모자라면 원 위), 좁은 창에서는 원 아래,
            // 높이가 모자란 좁은 창에서는 원 오른쪽이다. 목록 높이는 실제로 남은 자리까지만 잡아 끝 줄까지 스크롤된다.
            double gap = this.Token("Space.Sm", 8d);
            double left;
            double top;
            double room;
            double width;
            bool placeAbove = false;

            // 원 오른쪽 · 아래로 놓는 카드는 가운데 원 옆 버튼(오른쪽 아래 대각선, 검색 칸을 피해 밀렸을 수 있다)이 닿는 데까지도 피한다.
            double reach = Math.Max(this.hubRadius, this.hubButtonReach);

            if (this.listBesideHub)
            {
                left = center.X + reach + gap;
                width = Math.Max(ListRowFloor, Math.Min(ListWidth, area.Width - EdgeMargin - left));
                top = EdgeMargin;
                room = area.Height - (2d * EdgeMargin);
            }
            else
            {
                double below = center.Y + reach + gap;
                double roomBelow = area.Height - EdgeMargin - below;
                double roomAbove = center.Y - this.hubRadius - gap - EdgeMargin;

                placeAbove = !this.browseMode && roomAbove > roomBelow;
                room = placeAbove ? roomAbove : roomBelow;
                width = Math.Max(ListRowFloor, Math.Min(ListWidth, area.Width - (2d * EdgeMargin)));
                left = Math.Max(EdgeMargin, Math.Min(center.X - (width / 2d), area.Width - EdgeMargin - width));
                top = below;
            }

            // 목록 높이는 카드 높이 상한에서 제목 · 여백을 실제로 뺀 나머지다(DockPanel 이 채운다) — 머리 높이를 추정값으로 빼면 줄이 들어갈
            // 자리에서도 표시 영역이 한 줄보다 낮아진다.
            this.ListCard.Width = width;
            this.EntryList.MaxHeight = ListMaxHeight;
            this.ListCard.MaxHeight = Math.Max(ListRowFloor + ListChromeHeight, room);
            this.ListCard.Visibility = Visibility.Visible;
            this.ListCard.Measure(new Size(width, double.PositiveInfinity));

            if (placeAbove)
            {
                top = center.Y - this.hubRadius - gap - this.ListCard.DesiredSize.Height;
            }

            Canvas.SetLeft(this.ListCard, left);
            Canvas.SetTop(this.ListCard, Math.Max(EdgeMargin, top));
        }

        // 좁은 창 목록의 최상위 — 최상위가 하나뿐이면 그 아래부터.
        private List<MenuNode> BrowseTopItems()
        {
            return this.autoRoot != null ? this.autoRoot.Children : this.roots;
        }

        // 목록 줄을 다시 만든다. 목록이 열린 채 다시 배치만 했을 뿐 줄이 앞과 같으면(같은 항목 · 같은 종류 · 같은 순서) 고른 줄을 그대로 둔다 —
        // 크기 변화나 가운데 원 옆 버튼 변경으로 다시 그려도 ↑↓ 로 고른 줄이 첫 줄로 돌아가 Enter 가 다른 화면을 열지 않는다. 목록을 닫으면 줄을
        // 비우므로(FillCard) 다시 연 목록은 첫 줄에서 시작한다.
        private void FillList(List<MenuNode> entries, bool withBack, MenuNode openRow)
        {
            List<ListEntry> before = new List<ListEntry>();

            foreach (ListBoxItem old in this.EntryList.Items)
            {
                before.Add((ListEntry)old.Tag);
            }

            int keptIndex = this.EntryList.SelectedIndex;
            this.EntryList.Items.Clear();

            if (withBack)
            {
                this.EntryList.Items.Add(this.ListRow(BackGlyph, "Back", string.Empty, null, ListRowKind.Back));
            }

            if (openRow != null)
            {
                this.EntryList.Items.Add(this.ListRow(string.Empty, "Open " + openRow.Text, string.Empty, openRow, ListRowKind.Open));
            }

            foreach (MenuNode node in entries)
            {
                string glyph = node.Openable && node.Children.Count == 0
                        ? string.Empty
                        : (node.Glyph.Length > 0 ? node.Glyph : FolderGlyph);
                this.EntryList.Items.Add(this.ListRow(glyph, node.Text, this.PathText(node), node, ListRowKind.Item));
            }

            this.rowsUnchanged = before.Count > 0 && this.SameRows(before);

            if (this.EntryList.Items.Count > 0)
            {
                this.EntryList.SelectedIndex = keptIndex >= 0 && this.rowsUnchanged
                        ? keptIndex
                        : (withBack && this.EntryList.Items.Count > 1 ? 1 : 0);
            }
        }

        private bool SameRows(List<ListEntry> before)
        {
            if (before.Count != this.EntryList.Items.Count)
            {
                return false;
            }

            for (int i = 0; i < before.Count; i++)
            {
                ListEntry now = (ListEntry)((ListBoxItem)this.EntryList.Items[i]).Tag;

                if (!ReferenceEquals(now.Node, before[i].Node) || now.Kind != before[i].Kind)
                {
                    return false;
                }
            }

            return true;
        }

        // 줄 하나 — 글리프 · 이름 · 위치. 위치 칸은 내용만큼만 쓰되 상한(OnListRowSizeChanged)을 넘지 않고 말줄임하며, 남는 폭은 모두 이름이 받는다.
        private ListBoxItem ListRow(string glyph, string text, string path, MenuNode node, ListRowKind kind)
        {
            Grid row = new Grid();
            ColumnDefinition iconColumn = new ColumnDefinition();
            iconColumn.Width = GridLength.Auto;
            ColumnDefinition nameColumn = new ColumnDefinition();
            nameColumn.Width = new GridLength(1d, GridUnitType.Star);
            ColumnDefinition pathColumn = new ColumnDefinition();
            pathColumn.Width = GridLength.Auto;
            row.ColumnDefinitions.Add(iconColumn);
            row.ColumnDefinitions.Add(nameColumn);
            row.ColumnDefinitions.Add(pathColumn);

            TextBlock icon = new TextBlock();
            icon.Text = glyph;
            icon.Width = ListGlyphWidth;
            icon.FontFamily = this.TryFindResource("Font.Family.Icon") as FontFamily;
            icon.FontSize = this.Token("Font.Size.Icon", 11d) + 2d;
            icon.VerticalAlignment = VerticalAlignment.Center;
            TextOptions.SetTextRenderingMode(icon, TextRenderingMode.Grayscale);
            row.Children.Add(icon);

            TextBlock caption = new TextBlock();
            caption.Text = text;
            caption.FontWeight = this.TokenWeight(kind == ListRowKind.Open ? "Font.Weight.Emphasis" : "Font.Weight.Body");
            caption.TextTrimming = TextTrimming.CharacterEllipsis;
            caption.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(caption, 1);
            row.Children.Add(caption);

            TextBlock pathBlock = new TextBlock();
            pathBlock.Text = path;
            pathBlock.Margin = new Thickness(12d, 0d, 0d, 0d);
            pathBlock.FontSize = this.Token("Font.Size.Helper", 12d);
            pathBlock.Foreground = this.TokenBrush("Brush.TextSecondary");
            pathBlock.TextAlignment = TextAlignment.Right;
            pathBlock.MaxWidth = 0d;
            pathBlock.Visibility = path.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            pathBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            pathBlock.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(pathBlock, 2);
            row.Children.Add(pathBlock);
            row.SizeChanged += this.OnListRowSizeChanged;

            ListBoxItem item = new ListBoxItem();
            item.Content = row;
            item.Tag = new ListEntry(node, kind);
            return item;
        }

        // 위치 칸의 상한은 줄의 실제 폭(스크롤바 · 줄 여백을 뺀 자리)에서 글리프 칸을 뺀 나머지의 40% 이고, 위치 칸의 왼쪽 여백도 그 안에 든다.
        // 줄 폭은 목록이 정하므로(내용이 바꾸지 않는다) 여기서 상한을 바꿔도 줄 폭이 다시 바뀌지 않는다. 상한이 0 이하이거나 위치가 비면 칸을 접어
        // 왼쪽 여백도 이름에게 준다.
        private void OnListRowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            Grid row = (Grid)sender;
            FrameworkElement icon = (FrameworkElement)row.Children[0];
            TextBlock pathBlock = (TextBlock)row.Children[2];
            double cap = ((row.ActualWidth - icon.ActualWidth) * PathMaxShare) - pathBlock.Margin.Left;

            pathBlock.MaxWidth = Math.Max(0d, cap);
            pathBlock.Visibility = cap > 0d && pathBlock.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // 부모 이름을 " › " 로 이은 위치 — 자동 시작점(최상위 하나)은 빼고 적는다.
        private string PathText(MenuNode node)
        {
            List<string> names = new List<string>();
            MenuNode ancestor = node.Parent;

            while (ancestor != null && !ReferenceEquals(ancestor, this.autoRoot))
            {
                names.Insert(0, ancestor.Text);
                ancestor = ancestor.Parent;
            }

            return string.Join(" › ", names.ToArray());
        }

        // 이름에 검색어가 든 항목 — 검색어로 시작하는 것이 먼저, 그 안에서 열 수 있는 항목이 폴더보다 먼저, 같으면 목록 순서다.
        private List<MenuNode> SearchMatches(string text)
        {
            List<KeyValuePair<int, MenuNode>> ranked = new List<KeyValuePair<int, MenuNode>>();

            foreach (MenuNode node in this.allNodes)
            {
                if (ReferenceEquals(node, this.autoRoot))
                {
                    continue;
                }

                int at = node.Text.IndexOf(text, StringComparison.OrdinalIgnoreCase);

                if (at >= 0)
                {
                    int rank = (at == 0 ? 0 : 2) + (node.Openable ? 0 : 1);
                    ranked.Add(new KeyValuePair<int, MenuNode>((rank * 100000) + ranked.Count, node));
                }
            }

            ranked.Sort(delegate(KeyValuePair<int, MenuNode> left, KeyValuePair<int, MenuNode> right)
            {
                return left.Key.CompareTo(right.Key);
            });

            List<MenuNode> matches = new List<MenuNode>();

            foreach (KeyValuePair<int, MenuNode> entry in ranked)
            {
                matches.Add(entry.Value);
            }

            return matches;
        }

        private void OnEntryListMouseUp(object sender, MouseButtonEventArgs e)
        {
            DependencyObject source = e.OriginalSource as DependencyObject;

            while (source != null && !(source is ListBoxItem))
            {
                source = VisualTreeHelper.GetParent(source);
            }

            ListBoxItem item = source as ListBoxItem;

            if (item != null)
            {
                e.Handled = true;
                this.ChooseEntry(item);
            }
        }

        // 목록의 줄을 고른다 — Back 은 위로, Open 은 들어간 화면 자신을 연다. 검색 결과는 열 수 있으면 연다.
        // More 와 그 안의 목록에서 화면이면서 자식이 있는 항목은 목록 안으로 들어가(Open 줄 + 자식) 화면 자신도 열 수 있게 하고,
        // 자식만 있는 폴더는 고리로 옮긴다. 좁은 창 목록은 자식이 있으면 그 안으로 들어간다(화면 자신은 안에서 Open 으로 연다).
        private void ChooseEntry(ListBoxItem item)
        {
            ListEntry entry = item.Tag as ListEntry;

            if (entry == null)
            {
                return;
            }

            if (entry.Kind == ListRowKind.Back)
            {
                if (this.listPurpose == ListPurpose.Inside)
                {
                    this.LeaveInside();
                }
                else
                {
                    this.BrowseUp();
                }

                return;
            }

            MenuNode node = entry.Node;
            bool fromMore = this.listPurpose == ListPurpose.More || this.listPurpose == ListPurpose.Inside;

            if (entry.Kind == ListRowKind.Open || (node.Openable && (this.listPurpose == ListPurpose.Search || node.Children.Count == 0)))
            {
                this.Activate(node);
                return;
            }

            if (fromMore && node.Openable && node.Children.Count > 0)
            {
                this.insideTrail.Push(node);
                this.listPurpose = ListPurpose.Inside;
                this.RequestLayout();
                return;
            }

            if (node.Children.Count > 0)
            {
                this.insideTrail.Clear();
                this.NavigateTo(node);
            }
        }

        // More 에서 들어간 목록에서 한 단계 밖으로 — 다 나오면 More 목록이다.
        private void LeaveInside()
        {
            if (this.insideTrail.Count > 0)
            {
                this.insideTrail.Pop();
            }

            this.listPurpose = this.insideTrail.Count > 0 ? ListPurpose.Inside : ListPurpose.More;
            this.RequestLayout();
        }

        // 좁은 창 목록에서 한 단계 위로 — 자동 시작점(최상위 하나) 바로 아래면 최상위 목록이다.
        private bool BrowseUp()
        {
            if (this.browseNode == null)
            {
                return false;
            }

            MenuNode parent = this.browseNode.Parent;
            this.browseNode = parent == null || ReferenceEquals(parent, this.autoRoot) ? null : parent;
            this.RequestLayout();
            return true;
        }

        // 폴더 하나를 고른 자리로 옮긴다 — 고리에서는 그 폴더의 자식 고리가 보이도록 가운데와 고른 자리를 맞추고,
        // 좁은 창 목록에서는 그 폴더 안을 보인다. 검색 · More 목록은 닫는다.
        private void NavigateTo(MenuNode folder)
        {
            List<MenuNode> chain = new List<MenuNode>();
            MenuNode step = folder;

            while (step != null && !ReferenceEquals(step, this.autoRoot))
            {
                chain.Insert(0, step);
                step = step.Parent;
            }

            this.browseNode = folder;
            this.insideTrail.Clear();

            if (chain.Count <= RingCount - 1)
            {
                this.centerNode = null;
                this.selection[0] = chain.Count > 0 ? chain[0] : null;
                this.selection[1] = chain.Count > 1 ? chain[1] : null;
            }
            else
            {
                this.centerNode = chain[chain.Count - 3];
                this.selection[0] = chain[chain.Count - 2];
                this.selection[1] = folder;
            }

            this.listPurpose = ListPurpose.None;

            if (this.SearchBox.Text.Length > 0)
            {
                this.SearchBox.Text = string.Empty;
            }

            this.RequestLayout();
        }

        // ===== 키보드 =====

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            bool searching = this.SearchBox.Text.Trim().Length > 0;

            if (searching)
            {
                this.listPurpose = ListPurpose.Search;
                this.CancelExpand();
                this.CloseSegmentToolTips();
            }
            else if (this.listPurpose == ListPurpose.Search)
            {
                this.listPurpose = ListPurpose.None;
            }

            this.RequestLayout();
        }

        // 검색 중의 Esc 는 검색만, More 목록(과 그 안)의 Esc 는 목록만 닫는다. 그 밖의 Esc 는 처리하지 않아 호스트가 닫는다.
        private void OnSearchPreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool listShown = this.ListCard.Visibility == Visibility.Visible;

            switch (e.Key)
            {
                case Key.Escape:
                    if (this.SearchBox.Text.Length > 0)
                    {
                        this.SearchBox.Text = string.Empty;
                        e.Handled = true;
                    }
                    else if (this.listPurpose == ListPurpose.More || this.listPurpose == ListPurpose.Inside)
                    {
                        this.insideTrail.Clear();
                        this.listPurpose = ListPurpose.None;
                        this.RequestLayout();
                        e.Handled = true;
                    }

                    break;

                case Key.Down:
                case Key.Up:
                    if (listShown && this.EntryList.Items.Count > 0)
                    {
                        int next = this.EntryList.SelectedIndex + (e.Key == Key.Down ? 1 : -1);
                        this.EntryList.SelectedIndex = Math.Max(0, Math.Min(this.EntryList.Items.Count - 1, next));
                        this.RevealSelection();
                        e.Handled = true;
                    }

                    break;

                case Key.Enter:
                    // 누름 하나에 한 번만 — Enter 를 뗄 때까지(OnSearchPreviewKeyUp) 다시 처리하지 않는다. 길게 누른 반복 입력은 다른 키가
                    // 끼어들면 반복으로 표시되지 않으므로 IsRepeat 만으로는 방금 연 목록(More · 폴더 안)의 줄이 이어서 열리는 것을 못 막는다.
                    if (e.IsRepeat || this.enterHeld)
                    {
                        e.Handled = true;
                        break;
                    }

                    this.enterHeld = true;
                    this.CancelExpand();

                    if (listShown)
                    {
                        // 목록이 떠 있으면 목록의 줄만 연다 — 검색 결과가 없으면 아무것도 열지 않는다(고리 위의 화면으로 넘어가지 않는다).
                        if (this.EntryList.SelectedItem is ListBoxItem)
                        {
                            this.ChooseEntry((ListBoxItem)this.EntryList.SelectedItem);
                        }

                        e.Handled = true;
                    }
                    else
                    {
                        // 포인터 아래 조각에 클릭과 같은 동작 — 안쪽 고리에서는 열고, 셋째 고리의 자식 있는 항목은 먼저 안으로 들어가며,
                        // More 조각은 나머지 목록을 띄운다.
                        SegmentInfo pointed = this.SegmentUnderPointer();

                        if (pointed != null)
                        {
                            this.SegmentAction(pointed);
                            e.Handled = true;
                        }
                    }

                    break;

                case Key.Back:
                    if (this.SearchBox.Text.Length == 0)
                    {
                        e.Handled = this.browseMode ? this.BrowseUp() : this.GoUp();
                    }

                    break;
            }
        }

        // Alt 를 누른 채 Enter 를 떼면 떼는 키는 Key.System 이고 실제 키는 SystemKey 에 온다 — 그때도 푼다. Alt+Enter 누름은 Key.System 이라
        // OnSearchPreviewKeyDown 의 Enter 로 처리되지 않는다.
        private void OnSearchPreviewKeyUp(object sender, KeyEventArgs e)
        {
            Key released = e.Key == Key.System ? e.SystemKey : e.Key;

            if (released == Key.Enter)
            {
                this.enterHeld = false;
            }
        }

        // 누른 채 포커스가 떠나면 떼는 입력이 여기로 오지 않는다 — 다음에 돌아왔을 때 첫 Enter 가 버려지지 않게 푼다.
        private void OnSearchLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            this.enterHeld = false;
        }

        // ===== 토큰 · 값 =====

        private double Token(string key, double fallback)
        {
            object value = this.TryFindResource(key);

            return value is double ? (double)value : fallback;
        }

        private FontWeight TokenWeight(string key)
        {
            object value = this.TryFindResource(key);

            return value is FontWeight ? (FontWeight)value : FontWeights.Normal;
        }

        private Brush TokenBrush(string key)
        {
            return this.TryFindResource(key) as Brush ?? Brushes.Transparent;
        }

        private static string ToKeyString(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture).Trim();
        }

        private static bool IsTrue(object value)
        {
            if (value is bool)
            {
                return (bool)value;
            }

            string text = ToKeyString(value);

            return string.Equals(text, "Y", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(text, "1", StringComparison.Ordinal)
                    || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
        }

        // MDL2 16진 코드("F12B") → 글리프 한 글자. 비었거나 해석할 수 없으면 빈 문자열.
        private static string ResolveGlyph(object value)
        {
            string text = ToKeyString(value);
            int code;

            if (text.Length == 0
                    || !int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)
                    || code <= 0 || code > 0xFFFF)
            {
                return string.Empty;
            }

            return ((char)code).ToString();
        }

        // 항목 하나 — 원본 행과 부모-자식 연결.
        private sealed class MenuNode
        {
            public MenuNode(object value, string key, string text, string glyph, bool openable, object row)
            {
                this.Value = value;
                this.Key = key;
                this.Text = text ?? string.Empty;
                this.Glyph = glyph;
                this.Openable = openable;
                this.Row = row;
                this.Children = new List<MenuNode>();
            }

            public object Value { get; private set; }

            public string Key { get; private set; }

            public string Text { get; private set; }

            public string Glyph { get; private set; }

            public bool Openable { get; private set; }

            public object Row { get; private set; }

            public MenuNode Parent { get; set; }

            public List<MenuNode> Children { get; private set; }
        }

        // 조각의 이름 칸 — 주어진 폭에서 낱말이 쪼개지는지 스스로 잰다. "…" 처리를 잠시 끄고 WrapWithOverflow 로 배치하면 WPF 줄바꿈 규칙
        // (공백 · 하이픈 · 소프트 하이픈 등)이 허락하는 자리에서만 줄이 바뀌고 그보다 넓은 덩어리는 넘치므로, 자르기 전의 내용 폭(MeasureOverride —
        // Measure 는 결과를 주어진 폭으로 자른다)이 폭을 넘으면 Wrap 에서는 그 덩어리가 쪼개진다. 화면에 놓인 칸 자신을 재므로 상속 글꼴 · 언어 ·
        // 숫자 바꿔 쓰기가 화면과 같다.
        private sealed class LabelText : TextBlock
        {
            internal bool BreaksWord(double width)
            {
                TextWrapping wrapping = this.TextWrapping;
                TextTrimming trimming = this.TextTrimming;

                this.TextWrapping = TextWrapping.WrapWithOverflow;
                this.TextTrimming = TextTrimming.None;
                double content = this.MeasureOverride(new Size(width, double.PositiveInfinity)).Width;
                this.TextWrapping = wrapping;
                this.TextTrimming = trimming;

                return content > width + LayoutEpsilon;
            }

            // 주어진 폭에서 이름이 다 보이지 않는지 — "…" 처리를 잠시 끄고 지금 줄바꿈 방식으로 잰 내용(MeasureOverride 는 높이 한도로
            // 자르지 않는다)이 폭이나 높이 한도(MaxHeight)를 넘으면 화면에서는 잘려 "…" 가 붙는다.
            internal bool Overflows(double width)
            {
                TextTrimming trimming = this.TextTrimming;

                this.TextTrimming = TextTrimming.None;
                Size content = this.MeasureOverride(new Size(width, double.PositiveInfinity));
                this.TextTrimming = trimming;

                return content.Width > width + LayoutEpsilon || content.Height > this.MaxHeight + LayoutEpsilon;
            }
        }

        // 목록 줄에 붙는 정보 — 항목(Back 은 null)과 줄 종류.
        private sealed class ListEntry
        {
            public ListEntry(MenuNode node, ListRowKind kind)
            {
                this.Node = node;
                this.Kind = kind;
            }

            public MenuNode Node { get; private set; }

            public ListRowKind Kind { get; private set; }
        }

        // 고리 조각에 붙는 정보 — 고리 번호 · 항목 · More 여부 · 고른 조각 여부 · 같은 고리의 항목들.
        private sealed class SegmentInfo
        {
            public SegmentInfo(int ring, MenuNode node, bool isMore, bool isChosen, List<MenuNode> siblings)
            {
                this.Ring = ring;
                this.Node = node;
                this.IsMore = isMore;
                this.IsChosen = isChosen;
                this.Siblings = siblings;
            }

            public int Ring { get; private set; }

            public MenuNode Node { get; private set; }

            public bool IsMore { get; private set; }

            public bool IsChosen { get; private set; }

            public List<MenuNode> Siblings { get; private set; }
        }
    }
}
