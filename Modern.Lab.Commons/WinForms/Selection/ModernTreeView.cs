using System;
using System.ComponentModel;
using System.Drawing;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.WinForms.Controls.Selection
{
    /// <summary>
    /// System.Windows.Forms.TreeView의 대체 컨트롤 (조직도·분류 계층 선택;
    /// WPF ModernTreeViewControl을 ElementHost로 호스팅).
    ///
    /// TreeNode를 코드로 쌓는 대신, 서버 조직 테이블(평면 자기참조:
    /// 키/부모키/명칭)을 DataSource로 그대로 할당한다. 부모 키가 비어 있거나
    /// 목록에 없는 행이 루트가 된다.
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("SelectedValueChanged")]
    public class ModernTreeView : WpfElementHostBase<Modern.Lab.Controls.Wpf.Selection.ModernTreeViewControl>
    {
        private object dataSource;

        // 디자인 타임 WPF 생성이 실패한 경우(Wpf == null)에도 속성 그리드가
        // 동작하도록 하는 폴백 저장소.
        private string fallbackIdMember;
        private string fallbackParentIdMember;
        private string fallbackDisplayMember;
        private string fallbackForeColorMember;
        private string fallbackIconMember;
        private string fallbackSubTextMember;
        private string fallbackBadgeMember;
        private string fallbackBadgeColorMember;
        private bool fallbackBadgeAutoColor;
        private string fallbackBadgeGroupMember;
        private string fallbackBadgeSemanticMember;
        private Modern.Lab.Controls.Wpf.Common.ChipShape fallbackBadgeShape;
        private bool fallbackShowGuideLines;
        private string fallbackEmptyText = "No data";

        /// <summary>선택 노드가 바뀔 때 발생한다.</summary>
        public event EventHandler SelectedValueChanged;

        /// <summary>
        /// 노드를 더블클릭하거나, 노드를 고른 채 Enter 를 누를 때 발생한다 — <c>ListView.ItemActivate</c> 와 같은 뜻(2026-11-26).
        /// 화살표로 노드를 옮길 때는 발생하지 않는다. 처리기는 <see cref="SelectedValue"/> · <see cref="SelectedItem"/> 으로 노드를 읽는다.
        /// 처리기가 있을 때만 내부 WPF 이벤트를 구독한다 — 없으면 트리가 Enter 를 가져가지 않아 폼의 확인 버튼(AcceptButton)이 받는다.
        /// </summary>
        public event EventHandler ItemActivate
        {
            add
            {
                this.itemActivate += value;
                this.SyncItemActivateHook();
            }

            remove
            {
                this.itemActivate -= value;
                this.SyncItemActivateHook();
            }
        }

        private EventHandler itemActivate;

        /// <summary>적절한 기본 크기로 컨트롤을 생성한다.</summary>
        public ModernTreeView()
        {
            this.Size = new Size(200, 300);
            this.fallbackIdMember = string.Empty;
            this.fallbackParentIdMember = string.Empty;
            this.fallbackDisplayMember = string.Empty;
            this.fallbackForeColorMember = string.Empty;
            this.fallbackIconMember = string.Empty;
            this.fallbackSubTextMember = string.Empty;
            this.fallbackBadgeMember = string.Empty;
            this.fallbackBadgeColorMember = string.Empty;
            this.fallbackBadgeAutoColor = false;
            this.fallbackBadgeGroupMember = string.Empty;
            this.fallbackBadgeSemanticMember = string.Empty;
            this.fallbackBadgeShape = Modern.Lab.Controls.Wpf.Common.ChipShape.Rounded;
            this.fallbackShowGuideLines = false;

            if (this.Wpf != null)
            {
                this.Wpf.SelectedValueChanged += this.OnWpfSelectedValueChanged;
            }
        }

        /// <summary>
        /// 트리를 구성할 행 목록: 키/부모키/명칭 컬럼을 가진 DataTable, DataView,
        /// IList 또는 임의의 IEnumerable. null이면 트리를 비운다.
        /// 재할당 시 기존 SelectedValue가 새 트리에 없으면 미선택으로 초기화된다.
        /// DataTable/DataView 소스는 Id/ParentId/Display/ForeColor 멤버 컬럼이 없으면
        /// 빈 컬럼으로 자동 보장한다 — 폼에서 컬럼 목록을 다시 나열할 필요가 없다.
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
                    this.IdMember, this.ParentIdMember, this.DisplayMember, this.ForeColorMember,
                    this.IconMember, this.SubTextMember, this.BadgeMember, this.BadgeColorMember,
                    this.BadgeGroupMember, this.BadgeSemanticMember
                });

                if (this.Wpf != null)
                {
                    this.Wpf.ItemsSource = DataSourceConverter.ToItemsSource(value);
                }
            }
        }

        /// <summary>노드 키로 사용할 컬럼/속성 이름.</summary>
        [Category("Modern")]
        [Description("Column/property name used as the node key")]
        [DefaultValue("")]
        public string IdMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.IdMemberPath;
                }

                return this.fallbackIdMember;
            }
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
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.ParentIdMemberPath;
                }

                return this.fallbackParentIdMember;
            }
            set
            {
                this.fallbackParentIdMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.ParentIdMemberPath = value;
                }
            }
        }

        /// <summary>노드 표시 텍스트로 사용할 컬럼/속성 이름(WinForms 호환 이름).</summary>
        [Category("Modern")]
        [Description("Column/property name used as the node display text")]
        [DefaultValue("")]
        public string DisplayMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.DisplayMemberPath;
                }

                return this.fallbackDisplayMember;
            }
            set
            {
                this.fallbackDisplayMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.DisplayMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 노드 텍스트 색으로 사용할 컬럼/속성 이름 (선택 사항).
        /// 값은 "#DC2626" 같은 색 문자열 — 비어 있거나 해석 불가면 기본색.
        /// 상태(Scrap 등)에 따라 노드를 색으로 구분할 때 쓴다.
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the node text color — value is a #RRGGBB color string")]
        [DefaultValue("")]
        public string ForeColorMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.ForeColorMemberPath;
                }

                return this.fallbackForeColorMember;
            }
            set
            {
                this.fallbackForeColorMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.ForeColorMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 노드 글리프로 사용할 컬럼/속성 이름 (선택 사항). 값은 프리셋 이름
        /// (Disc/Chip/Slice/Stack/Box/Folder/Dot, 대소문자 무시) 또는 Segoe MDL2
        /// Assets 글리프 16진 코드("E950"). 비었거나 해석 불가하면 아이콘 없음.
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the node glyph — preset (Disc/Chip/Slice/Stack/Box/Folder/Dot) or an MDL2 hex code")]
        [DefaultValue("")]
        public string IconMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.IconMemberPath;
                }

                return this.fallbackIconMember;
            }
            set
            {
                this.fallbackIconMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.IconMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 보조 텍스트로 사용할 컬럼/속성 이름 (선택 사항). 주 텍스트 뒤에
        /// 흐린 색으로 붙는다 — 모델/분류처럼 ID만으로 부족한 문맥 한 조각.
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the sub text — shown dimmed after the main text")]
        [DefaultValue("")]
        public string SubTextMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.SubTextMemberPath;
                }

                return this.fallbackSubTextMember;
            }
            set
            {
                this.fallbackSubTextMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.SubTextMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 행 오른쪽 끝 상태 배지 텍스트로 사용할 컬럼/속성 이름 (선택 사항).
        /// 값이 빈 행은 배지를 그리지 않는다. BadgeColorMember와 짝.
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the status badge text — shown as a badge at the row end")]
        [DefaultValue("")]
        public string BadgeMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeMemberPath;
                }

                return this.fallbackBadgeMember;
            }
            set
            {
                this.fallbackBadgeMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 배지 배경색으로 사용할 컬럼/속성 이름 (선택 사항). 값은 "#FEE2E2"
        /// 같은 색 문자열 — 글자색은 배경에서 자동 유도(그리드 배지와 동일 규칙).
        /// 비었거나 해석 불가하면 중립 회색 배지.
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the badge background — #RRGGBB color string, text color derived automatically")]
        [DefaultValue("")]
        public string BadgeColorMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeColorMemberPath;
                }

                return this.fallbackBadgeColorMember;
            }
            set
            {
                this.fallbackBadgeColorMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeColorMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 배지 배경색을 배지 값 자체에서 자동 유도할지 여부 (기본 false) —
        /// 같은 값은 어떤 화면·어떤 조회에서든 항상 같은 색 (그리드
        /// BadgeAutoColor와 동일 규칙). 색 우선순위:
        /// BadgeColorMember &gt; BadgeSemanticMember &gt; BadgeGroupMember &gt; BadgeAutoColor.
        /// </summary>
        [Category("Modern")]
        [Description("Derive the badge background from the badge value itself (same value = always the same color)")]
        [DefaultValue(false)]
        public bool BadgeAutoColor
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeAutoColor;
                }

                return this.fallbackBadgeAutoColor;
            }
            set
            {
                this.fallbackBadgeAutoColor = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeAutoColor = value;
                }
            }
        }

        /// <summary>
        /// 배지 색 그룹 키로 사용할 컬럼/속성 이름 (선택 사항) — 쿼리가 판정한
        /// 그룹을 내려주는 표준 경로. 정수면 Palette 인덱스 직결, 문자열이면
        /// 그 키에서 색을 유도한다 (그리드 BadgeGroupMember와 동일 규칙).
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the badge color group key — integer = Palette index, string = derived from the key")]
        [DefaultValue("")]
        public string BadgeGroupMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeGroupMemberPath;
                }

                return this.fallbackBadgeGroupMember;
            }
            set
            {
                this.fallbackBadgeGroupMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeGroupMemberPath = value;
                }
            }
        }

        /// <summary>
        /// 배지 의미 어휘로 사용할 컬럼/속성 이름 (선택 사항) — "Y"/"N",
        /// "success"/"warning"/"error"/"info"/"neutral" 판정 어휘를
        /// SemanticColors 표준색으로 그린다 (그리드 BadgeSemanticMember와 동일).
        /// </summary>
        [Category("Modern")]
        [Description("Column/property name for the badge semantic word — Y/N, success/warning/error/info/neutral")]
        [DefaultValue("")]
        public string BadgeSemanticMember
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeSemanticMemberPath;
                }

                return this.fallbackBadgeSemanticMember;
            }
            set
            {
                this.fallbackBadgeSemanticMember = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeSemanticMemberPath = value;
                }
            }
        }

        /// <summary>상태 배지 모양 (기본 Rounded=둥근 사각, Pill=알약).</summary>
        [Category("Modern")]
        [Description("Status badge shape — Rounded (default) or Pill")]
        [DefaultValue(Modern.Lab.Controls.Wpf.Common.ChipShape.Rounded)]
        public Modern.Lab.Controls.Wpf.Common.ChipShape BadgeShape
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.BadgeShape;
                }

                return this.fallbackBadgeShape;
            }
            set
            {
                this.fallbackBadgeShape = value;

                if (this.Wpf != null)
                {
                    this.Wpf.BadgeShape = value;
                }

                this.InvalidateDesignTimePreview();
            }
        }

        /// <summary>
        /// 들여쓰기 레벨마다 옅은 세로 가이드라인을 그린다 (기본 false).
        /// 3단 이상 깊은 계보에서 부모-자식 소속을 또렷하게 한다.
        /// </summary>
        [Category("Modern")]
        [Description("Show indent guide lines (default false)")]
        [DefaultValue(false)]
        public bool ShowGuideLines
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.ShowGuideLines;
                }

                return this.fallbackShowGuideLines;
            }
            set
            {
                this.fallbackShowGuideLines = value;

                if (this.Wpf != null)
                {
                    this.Wpf.ShowGuideLines = value;
                }
            }
        }

        /// <summary>
        /// 노드가 하나도 없을 때 가운데에 표시할 안내 문구.
        /// 기본 "No data" — 화면 문맥에 맞게 바꾸거나 빈 문자열로 끈다.
        /// </summary>
        [Category("Modern")]
        [Description("Message shown when there are no nodes (empty string = hidden)")]
        [DefaultValue("No data")]
        [Localizable(true)]
        public string EmptyText
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.EmptyText;
                }

                return this.fallbackEmptyText;
            }
            set
            {
                this.fallbackEmptyText = value;

                if (this.Wpf != null)
                {
                    this.Wpf.EmptyText = value;
                }
            }
        }

        /// <summary>
        /// 선택 노드의 키 (IdMember 기준). null = 미선택.
        /// DataSource보다 먼저 설정해도 트리 구성 시 적용되고,
        /// 설정 시 선택 노드가 보이도록 조상이 자동 펼쳐진다.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object SelectedValue
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.SelectedValue;
                }

                return null;
            }
            set
            {
                if (this.Wpf != null)
                {
                    this.Wpf.SelectedValue = value;
                }
            }
        }

        /// <summary>선택 노드의 원본 행 (DataRowView 등). 미선택이면 null.</summary>
        [Browsable(false)]
        public object SelectedItem
        {
            get
            {
                if (this.Wpf != null)
                {
                    return this.Wpf.SelectedItem;
                }

                return null;
            }
        }

        /// <summary>모든 노드를 펼친다.</summary>
        public void ExpandAll()
        {
            if (this.Wpf != null)
            {
                this.Wpf.ExpandAll();
            }
        }

        /// <summary>모든 노드를 접는다.</summary>
        public void CollapseAll()
        {
            if (this.Wpf != null)
            {
                this.Wpf.CollapseAll();
            }
        }

        private void OnWpfSelectedValueChanged(object sender, EventArgs e)
        {
            if (this.SelectedValueChanged != null)
            {
                this.SelectedValueChanged(this, EventArgs.Empty);
            }
        }

        // 처리기 유무에 맞춰 WPF 이벤트 구독을 걸거나 푼다 — 두 번 걸리지 않도록 먼저 풀고 다시 건다.
        private void SyncItemActivateHook()
        {
            if (this.Wpf == null)
            {
                return;
            }

            this.Wpf.ItemActivate -= this.OnWpfItemActivate;

            if (this.itemActivate != null)
            {
                this.Wpf.ItemActivate += this.OnWpfItemActivate;
            }
        }

        private void OnWpfItemActivate(object sender, EventArgs e)
        {
            EventHandler handler = this.itemActivate;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
