using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Display;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Controls.Input;
using Modern.Lab.WinForms.Controls.Layout;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Hosting.Reporting
{
    public class ReportFormBase : ModernFormBase
    {
        private const string ChannelReport = "report";
        private const string ChannelCandidates = "candidates";
        private const string CandidateQueue = "report:candidates";
        private const int CandidateDelayMs = 250;
        private const string LoadingText = "Loading report...";
        private const string ResetGlyph = "";
        private const string RefreshGlyph = "";

        internal const int LabelWidth = 88;
        internal const int LabelGap = 8;
        private const int LeadHeight = 24;
        internal const int RowHeight = 40;
        internal const int FieldHeight = 32;

        private const int ConditionGap = 24;
        private const int ChipHeight = 24;
        private const int ChipGap = 8;
        private const int ChipClearWidth = 24;
        private const int ButtonWidth = 120;
        private const int ButtonGap = 8;
        private const int IdentityWidth = 250;
        private const int AsideWidth = 170;
        private const int KeyHeight = 30;
        private const int SummaryLineHeight = 17;
        private const int SummaryIconSize = 12;
        private const int StepNodeRadius = 13;
        private const string HoldGlyph = "\uE72E";
        private const string HoldText = "Hold";
        private const string ScrapText = "Scrap";
        private const int IndicatorHeight = 104;
        private const int BandCaptionHeight = 26;
        private const int BandChipHeight = 24;
        private const int BandChipPadding = 20;
        private const string CountFormat = "{0:N0} rows";
        private const int BandGap = 12;
        private const int StepMinWidth = 78;

        // 단계 표시(ModernStepIndicator)의 균등 배치 규칙 — 단계 폭은 가용 폭을 단계 수로 나눈 값(최대 118)이고 가운데로 모인다.
        // 그 폭이 48 보다 좁으면 단계가 접혀 자리를 알 수 없다. 묶음 칩을 제 구간의 첫 단계 위에 놓을 때만 쓴다.
        private const double StepFullWidth = 118d;
        private const double StepFoldWidth = 48d;
        private const int CollapseWidth = 32;
        private const string CollapseGlyph = "\uE70E";
        private const string ExpandGlyph = "\uE70D";
        private const string NoValueText = "-";

        private readonly List<ReportChain.IndicatorBand> indicatorBands = new List<ReportChain.IndicatorBand>();
        private ModernStepIndicator stepLine;
        private Panel chipPanel;
        private Panel summaryPanel;
        private Panel asidePanel;
        private List<ReportDefinition.SummaryLine> summaryLines = new List<ReportDefinition.SummaryLine>();
        private string elapsedText = string.Empty;
        private System.Drawing.Font summaryIconFont;
        private readonly List<ModernStatusBadge> bandChips = new List<ModernStatusBadge>();
        private ModernCardPanel indicatorCard;
        private Panel indicatorHost;
        private int indicatorMinWidth;
        private string candidateBasis;
        private int candidateTicket;
        private readonly List<ReportCondition> primaryConditions = new List<ReportCondition>();
        private readonly List<ReportCondition> drawerConditions = new List<ReportCondition>();
        private readonly List<ModernStatusBadge> chips = new List<ModernStatusBadge>();
        private readonly List<ModernButton> chipClears = new List<ModernButton>();
        private ReportDefinition definition;
        private ReportConditionDrawer drawer;
        private DataTable reportData;
        private ModernCardPanel searchCard;
        private Panel conditionArea;
        private Panel buttonArea;
        private ModernButton btnRefresh;
        private ModernButton btnConditions;
        private ModernButton btnCollapse;
        private ModernLabel lblSummary;
        private bool collapsed;
        private ModernLabel lblKey;
        private Panel mainZone;
        private Panel titlePanel;
        private ModernCardPanel gridCard;
        private ModernDataGrid grid;
        private DataTable listData;
        private RequestParameters appliedConditions;
        private RequestParameters linkConditions;
        private Func<bool> linkFocus;
        private string linkNotice;
        private int linkSearch;
        private int searchTicket;
        private bool settingConditions;
        private bool conditionsReady;
        private readonly List<IDisposable> searchCovers = new List<IDisposable>();
        private string heldNotice = string.Empty;
        private Form noticeWindow;

        public ReportFormBase()
        {
        }

        protected ModernDataGrid ReportGrid
        {
            get { return this.grid; }
        }

        protected DataTable ReportData
        {
            get { return this.reportData; }
        }

        /// <summary>
        /// 지금 목록을 만든 바탕 조건(후보 콤보를 뺀 조건)의 값 묶음 — 조회를 보낼 때의 값을, 그 응답이 목록으로 묶일 때 확정한다.
        /// 편집만 하고 조회하지 않은 값은 들어 있지 않다. 묶인 목록이 없으면(첫 조회 전 · 조회 실패) null 이다.
        /// 바탕 조건의 키는 값이 비어도 모두 들어 있어, 같은 조건을 쓰는 다른 리포트의 <see cref="OpenLink"/> 에 그대로 넘길 수 있다.
        /// </summary>
        protected RequestParameters AppliedConditions
        {
            get { return this.appliedConditions; }
        }

        /// <summary>
        /// 연결로 열기 — 다른 화면이 넘긴 바탕 조건으로 목록을 한 번 조회하고, 그 응답이 목록으로 묶이면 <paramref name="focus"/> 로 줄을 고르게 한다.
        /// 바탕 조건은 넘겨받은 값으로 맞추고(기간만 — 다른 종류는 그대로 둔다) 후보 콤보 둘은 비운다. 처음 표시되기 전에 부르면
        /// 기본 첫 조회 대신 이 조회만 나간다 — 셸은 새 화면을 보이기 전에, 이미 있는 화면은 다시 보이기 전에 부른다.
        /// 응답이 묶이면 정렬과 칸 필터를 풀고 <paramref name="focus"/> 를 부르며, 그것이 false 를 돌려주면 <paramref name="notFoundText"/> 를
        /// 한 번 알린다(화면이 숨겨졌거나 창이 최소화돼 있으면 다시 보일 때). 조회가 실패하면 일반 조회 실패다.
        /// 응답을 기다리는 동안 사용자가 조건을 바꾸거나 스스로 조회하면, 또는 새 연결이 오면 이 연결은 버린다 — 줄을 고르지 않고 알리지도 않으며,
        /// 늦게 온 응답은 목록을 바꾸지 않고 그 조회의 덮개는 그 자리에서 놓는다(공통 조회 잠금은 그 응답까지 남는다).
        /// </summary>
        /// <param name="conditions">바탕 조건의 값 묶음 — 이 리포트의 기간 조건 키가 모두 들어 있어야 한다(<see cref="AppliedConditions"/> 가 그런 묶음이다).</param>
        /// <param name="focus">묶인 목록에서 대상 줄을 고르는 화면의 함수 — 골랐으면 true. null 이면 고르지 않는다.</param>
        /// <param name="notFoundText">대상이 목록에 없을 때 알릴 글자. 비면 알리지 않는다.</param>
        protected void OpenLink(RequestParameters conditions, Func<bool> focus, string notFoundText)
        {
            if (conditions == null || this.definition == null || this.IsDisposed || IsDesignTime())
            {
                return;
            }

            this.CancelLink();
            this.linkConditions = conditions;
            this.linkFocus = focus;
            this.linkNotice = notFoundText ?? string.Empty;

            if (this.conditionsReady)
            {
                this.StartLink();
            }
        }

        protected void InitializeReport()
        {
            if (IsDesignTime() || this.definition != null)
            {
                return;
            }

            ReportDefinition report = new ReportDefinition();
            this.DefineReport(report);
            this.definition = report;

            this.BuildLayout();

            this.InitializeModernForm(this.mainZone);
            this.RegisterRefreshShortcut(this.btnRefresh);
            this.RegisterFindShortcut(this.grid);
            this.DeferredResize = true;
        }

        protected virtual void DefineReport(ReportDefinition report)
        {
        }

        protected virtual DataTable RequestReport(RequestParameters parameters)
        {
            throw new NotSupportedException("Report query is not connected.");
        }

        /// <summary>
        /// 후보 조회 자리 — 후보 콤보 쌍(<c>Candidates</c>)의 후보를 (자식, 부모) 쌍의 표로 돌려준다. 넘어오는 조건은 후보 콤보 자신을 뺀
        /// 나머지(기간 등)이고, 그 조건이 바뀔 때마다 다시 부른다. 리포트의 <c>.Server.cs</c> 가 재정의한다.
        /// </summary>
        protected virtual DataTable RequestCandidates(RequestParameters parameters)
        {
            throw new NotSupportedException("Candidate query is not connected.");
        }

        protected virtual void PrepareRows(DataTable rows)
        {
        }

        /// <summary>
        /// 목록 표 자리(2026-12-02) — 받은 표(<paramref name="received"/>)로 그리드에 붙일 다른 표를 만든다(예: 의뢰서 한 줄씩의 목록).
        /// 값을 돌려주면 그리드에는 그 표만 붙고(줄 순서 그대로), 받은 표는 칸 필터 값 · 엑셀 · 상태바 · <see cref="OnRowsShown"/> 의 원천으로
        /// 남는다 — 상태바의 행 수도 칸 필터를 통과한 받은 줄 수다. 칸 필터는 두 표에 같은 이름으로 있는 칸에만 둔다(받은 줄은 그 칸 값으로
        /// 거른다). 조회마다 한 번 부르고 조회 실패 때는 부르지 않는다. 기본은 null — 받은 표를 그대로 붙인다.
        /// </summary>
        protected virtual DataTable ListRows(DataTable received)
        {
            return null;
        }

        /// <summary>
        /// 보이는 줄이 바뀐 뒤 — 조회 결과를 붙였을 때와 칸 필터가 바뀌었을 때, 칸 필터를 통과한 줄(받은 표 순서)을 넘긴다(2026-12-02).
        /// 리포트가 제 판의 수나 줄 펼침 내용(그리드의 <c>RowDetails</c>)을 이 줄로 다시 짜 넣는 자리다. 조회 실패 · 빈 결과는 빈 목록이다
        /// (조회 실패는 <see cref="ReportData"/> 가 null 이다).
        /// </summary>
        protected virtual void OnRowsShown(IList<DataRow> rows)
        {
        }

        /// <summary>
        /// 그리드 카드 위 자리(2026-12-02) — 리포트가 제 판(예: 흐름 요약 판)을 조회 띠 아래 · 그리드 위에 붙인다. 높이는 논리 픽셀(배율을 곱한다)이고
        /// 판이 제 높이를 바꾸면 그리드가 나머지를 채운다. <see cref="InitializeReport"/> 뒤에 부른다(디자이너에서는 그리드가 없어 붙지 않는다).
        /// 내용은 리포트가 <see cref="OnRowsShown"/> 에서 채운다.
        /// </summary>
        protected void ShowHeader(Control header, int height)
        {
            if (header == null || this.mainZone == null)
            {
                return;
            }

            Panel spacer = this.Spacer();
            header.Dock = DockStyle.Top;
            header.Height = this.Px(height);
            this.mainZone.Controls.Add(spacer);
            this.mainZone.Controls.Add(header);
        }

        /// <summary>
        /// 제목 줄 오른쪽 자리(2026-12-04) — 리포트가 제 컨트롤(예: 조회 시각 글자)을 제목 줄의 오른쪽에 붙인다. 환경 표시가 있으면 그 왼쪽이다.
        /// 폭은 논리 픽셀(배율을 곱한다)이고 높이는 제목 줄 높이다. <see cref="InitializeReport"/> 뒤에 부른다. 내용은 리포트가 채운다 —
        /// 틀은 자리만 잡는다.
        /// </summary>
        protected void ShowTitleNote(Control note, int width)
        {
            if (note == null || this.titlePanel == null)
            {
                return;
            }

            note.Dock = DockStyle.Right;
            note.Width = this.Px(width);
            this.titlePanel.Controls.Add(note);
            this.titlePanel.Controls.SetChildIndex(note, 1);
        }

        /// <summary>
        /// 그리드 카드 안 아래 자리(2026-12-03) — 리포트가 제 판(예: 시간 기준 요약 한 줄)을 그리드(상태바 포함) 아래 · 카드 안에 붙인다.
        /// 높이는 논리 픽셀(배율을 곱한다)이고 그리드가 나머지를 채운다. <see cref="InitializeReport"/> 뒤에 부른다(디자이너에서는 그리드가 없어
        /// 붙지 않는다). 내용은 리포트가 <see cref="OnRowsShown"/> 에서 채운다.
        /// </summary>
        protected void ShowFooter(Control footer, int height)
        {
            if (footer == null || this.gridCard == null)
            {
                return;
            }

            footer.Dock = DockStyle.Bottom;
            footer.Height = this.Px(height);
            this.gridCard.Controls.Add(footer);
        }

        protected override void DeclareColumns()
        {
            if (this.grid != null && this.definition != null)
            {
                this.grid.ConfigureColumns(this.definition.BuildScreenColumns);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (this.definition == null || IsDesignTime() || this.DesignMode)
            {
                return;
            }

            if (this.definition.CandidatePicker != null)
            {
                this.definition.CandidatePicker.Attach(this);
            }

            // 기본값을 채우는 동안의 조건 변경 통지는 건너뛴다 — 아래에서 한 번에 맞추고, 먼저 와 있는 연결을 취소하지 않는다.
            this.settingConditions = true;

            try
            {
                foreach (ReportCondition condition in this.definition.Conditions)
                {
                    condition.ApplyDefault();
                }
            }
            finally
            {
                this.settingConditions = false;
            }

            this.conditionsReady = true;
            this.RefreshChips();
            this.ApplyIndicators(null);
            this.UpdateSearchState();
            this.WatchHostForDrawer();

            // 표시 전에 연결이 와 있으면 기본 첫 조회 대신 그 연결의 조회만 보낸다.
            if (this.linkConditions != null)
            {
                this.StartLink();
                return;
            }

            this.SyncCandidates();

            if (this.definition.SearchOnOpen)
            {
                this.ExecuteSearch();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            this.RetryHeldNotice();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            this.RetryHeldNotice();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            this.WatchNoticeWindow(null);
            base.OnHandleDestroyed(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (this.summaryIconFont != null)
            {
                this.summaryIconFont.Dispose();
                this.summaryIconFont = null;
            }

            this.UnwatchHostForDrawer();
            base.OnFormClosed(e);
        }

        internal void OnConditionChanged()
        {
            // 틀이 조건을 채우는 동안(첫 표시의 기본값 · 연결의 조건)은 건너뛴다 — 채운 쪽이 끝에 한 번 맞춘다.
            if (this.settingConditions)
            {
                return;
            }

            // 사용자가 조건을 고쳤다 — 기다리던 연결은 버린다.
            this.CancelLink();
            this.UpdateSearchState();
            this.RefreshChips();
            this.SyncCandidates();
        }

        /// <summary>후보 콤보에서 고른 값이 바뀌었다 — 바로 조회한다(Lot Management 와 같다).</summary>
        internal void OnCandidatePicked()
        {
            this.CancelLink();
            this.RefreshChips();
            this.ExecuteSearch();
        }

        internal void OnConditionEnter()
        {
            // 조건 칸(서랍 포함)의 Enter 는 조회 버튼과 같은 사용자 조회다 — 머리글 정렬을 푼다(2026-11-25).
            this.CancelLink();
            this.ClearSortsForSearch();
            this.ExecuteSearch();
            this.HideDrawer();
        }

        // 사용자가 시작한 조회가 실제로 나갈 때만 머리글 정렬을 푼다 — 필수 조건이 비어 조회가 막히면 정렬을 건드리지 않는다.
        private void ClearSortsForSearch()
        {
            if (this.definition != null && this.definition.RequiredComplete())
            {
                this.ClearGridSorts();
            }
        }

        private int Px(int logical)
        {
            return Modern.Lab.WinForms.Controls.Hosting.ScreenDpi.Scale(this, logical);
        }

        private void BuildLayout()
        {
            this.SuspendLayout();

            Panel titlePanel = this.BuildTitle();
            this.searchCard = this.BuildSearchCard();
            this.indicatorBands.AddRange(this.definition.IndicatorBands());
            this.indicatorCard = this.indicatorBands.Count > 0 && this.definition.ShowIndicator ? this.BuildIndicatorCard() : null;
            this.mainZone = this.BuildMainZone();

            this.Controls.Add(this.mainZone);

            if (this.indicatorCard != null)
            {
                this.Controls.Add(this.Spacer());
                this.Controls.Add(this.indicatorCard);
            }

            this.Controls.Add(this.Spacer());
            this.Controls.Add(this.searchCard);
            this.Controls.Add(this.Spacer());
            this.Controls.Add(titlePanel);

            this.ResumeLayout(false);
            this.LayoutConditions();
        }

        private Panel Spacer()
        {
            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = this.Px(8);
            return spacer;
        }

        private Panel BuildTitle()
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Top;
            panel.Height = this.Px(28);
            this.titlePanel = panel;

            ModernLabel title = new ModernLabel();
            title.Dock = DockStyle.Fill;
            title.Kind = LabelKind.Title;
            title.TitleBar = true;
            title.Text = this.definition.Title;
            panel.Controls.Add(title);

            if (this.definition.Environment.Length > 0)
            {
                ModernStatusBadge environment = new ModernStatusBadge();
                environment.Dock = DockStyle.Right;
                environment.Width = this.Px(60);
                environment.Semantic = SemanticKind.Neutral;
                environment.Shape = BadgeShape.Rounded;
                environment.Text = this.definition.Environment;
                panel.Controls.Add(environment);
            }

            return panel;
        }

        private ModernCardPanel BuildSearchCard()
        {
            ModernCardPanel card = new ModernCardPanel();
            card.Dock = DockStyle.Top;
            card.BackColor = ModernTheme.Surface;
            card.Padding = new Padding(this.Px(12), this.Px(8), this.Px(12), this.Px(8));

            int collapseSpan = this.definition.Collapsible ? CollapseWidth + ButtonGap : 0;
            this.buttonArea = new Panel();
            this.buttonArea.Size = new System.Drawing.Size(this.Px(collapseSpan + ButtonWidth * 2 + ButtonGap), this.Px(RowHeight));

            if (this.definition.Collapsible)
            {
                this.btnCollapse = this.NewButton(string.Empty, CollapseGlyph, ButtonKind.Subtle);
                this.btnCollapse.SetBounds(0, this.Px(4), this.Px(CollapseWidth), this.Px(FieldHeight));
                this.btnCollapse.Click += this.OnCollapseClick;
                this.buttonArea.Controls.Add(this.btnCollapse);
            }

            ModernButton btnReset = this.NewButton("Reset", ResetGlyph, ButtonKind.Subtle);
            btnReset.SetBounds(this.Px(collapseSpan), this.Px(4), this.Px(ButtonWidth), this.Px(FieldHeight));
            btnReset.Click += this.OnResetClick;

            this.btnRefresh = this.NewButton("Refresh", RefreshGlyph, ButtonKind.Primary);
            this.btnRefresh.SetBounds(this.Px(collapseSpan + ButtonWidth + ButtonGap), this.Px(4), this.Px(ButtonWidth), this.Px(FieldHeight));
            this.btnRefresh.Click += this.OnRefreshClick;

            this.buttonArea.Controls.Add(btnReset);
            this.buttonArea.Controls.Add(this.btnRefresh);

            this.lblSummary = new ModernLabel();
            this.lblSummary.Kind = LabelKind.Helper;
            this.lblSummary.Visible = false;

            this.btnConditions = this.NewButton("Conditions", ModernMenuGlyphs.Filter, ButtonKind.Secondary);
            this.btnConditions.Click += this.OnConditionsClick;

            this.conditionArea = new Panel();
            this.conditionArea.Dock = DockStyle.Fill;

            this.primaryConditions.AddRange(this.definition.PrimaryConditions());
            this.drawerConditions.AddRange(this.definition.DrawerConditions());

            foreach (ReportCondition condition in this.definition.Conditions)
            {
                condition.Build(this);
            }

            foreach (ReportCondition condition in this.primaryConditions)
            {
                if (condition.Lead != null)
                {
                    this.conditionArea.Controls.Add(condition.Lead);
                }

                this.conditionArea.Controls.Add(condition.Label);
                this.conditionArea.Controls.Add(condition.Editor);
            }

            foreach (ReportCondition condition in this.drawerConditions)
            {
                this.BuildChip(condition);
            }

            this.btnConditions.Visible = this.drawerConditions.Count > 0;
            this.conditionArea.Controls.Add(this.btnConditions);

            if (this.drawerConditions.Count > 0)
            {
                this.drawer = new ReportConditionDrawer(this, this.drawerConditions);
                this.drawer.VisibleChanged += delegate { this.btnConditions.Selected = this.drawer.Visible; };
            }

            card.Resize += delegate { this.LayoutConditions(); };

            card.Controls.Add(this.conditionArea);
            card.Controls.Add(this.lblSummary);
            card.Controls.Add(this.buttonArea);
            this.buttonArea.BringToFront();
            return card;
        }

        private void BuildChip(ReportCondition condition)
        {
            ReportCondition captured = condition;

            ModernStatusBadge chip = new ModernStatusBadge();
            chip.Shape = BadgeShape.Rounded;
            chip.Semantic = SemanticKind.Neutral;
            chip.AutoSize = true;
            chip.Cursor = WindowsCursors.Hand;
            chip.Visible = false;
            chip.Click += delegate { this.OpenDrawer(captured); };

            ModernButton clear = this.NewButton(string.Empty, ModernMenuGlyphs.Cancel, ButtonKind.Subtle);
            clear.Visible = false;
            clear.Click += delegate { captured.Clear(); };

            this.conditionArea.Controls.Add(chip);
            this.conditionArea.Controls.Add(clear);
            this.chips.Add(chip);
            this.chipClears.Add(clear);
        }

        private ModernButton NewButton(string text, string glyph, ButtonKind kind)
        {
            ModernButton button = new ModernButton();
            button.Text = text;
            button.Kind = kind;
            button.IconGlyph = glyph;
            button.Cursor = WindowsCursors.Hand;
            return button;
        }

        /// <summary>
        /// 인디케이터 띠 — 왼쪽에 고른 행의 키와 요약 줄, 가운데에 모든 묶음의 단계가 한 줄로 이어진 인디케이터(위에는 묶음 이름 칩이
        /// 제 구간의 첫 단계 위에), 오른쪽에 경과 시간과 작업 상태 범례가 선다. 단계 하나가 일시 하나 또는 작업 하나다.
        /// 창이 좁아 단계 글자가 들어가지 않으면 한 줄인 채로 칩과 단계가 함께 가로로 밀린다.
        /// </summary>
        private ModernCardPanel BuildIndicatorCard()
        {
            ModernCardPanel card = new ModernCardPanel();
            card.Dock = DockStyle.Top;
            card.BackColor = ModernTheme.Surface;
            card.Height = this.Px(IndicatorHeight);
            card.Padding = new Padding(this.Px(12), this.Px(8), this.Px(12), this.Px(8));

            this.indicatorHost = new Panel();
            this.indicatorHost.Dock = DockStyle.Fill;
            this.indicatorHost.Margin = new Padding(0);
            this.indicatorHost.AutoScroll = true;

            bool hasAside = this.HasAside();

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Margin = new Padding(0);
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, this.Px(BandCaptionHeight)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.ColumnCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, this.Px(IdentityWidth)));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, hasAside ? this.Px(AsideWidth) : 0));

            // 왼쪽 — 고른 행의 키 글자와 그 아래 요약 줄(리포트가 Summary 로 적은 것).
            Panel identity = new Panel();
            identity.Dock = DockStyle.Fill;
            identity.Margin = new Padding(0);

            this.summaryPanel = new PaintPanel();
            this.summaryPanel.Dock = DockStyle.Fill;
            this.summaryPanel.Paint += this.OnSummaryPaint;
            identity.Controls.Add(this.summaryPanel);

            this.lblKey = new ModernLabel();
            this.lblKey.Dock = DockStyle.Top;
            this.lblKey.Height = this.Px(KeyHeight);
            this.lblKey.Margin = new Padding(0);
            this.lblKey.Kind = LabelKind.Title;
            this.lblKey.Text = NoValueText;
            identity.Controls.Add(this.lblKey);

            layout.Controls.Add(identity, 0, 0);
            layout.SetRowSpan(identity, 2);

            // 가운데 위 — 묶음 이름 칩. 지금 그 단계에 있는 행 수가 붙는다(표시만 — 누르는 것이 아니다).
            // 폭은 글자(단계명 + 건수)에 맞춰 재고, 자리는 제 구간의 첫 단계 위다(LayoutBandChips).
            this.chipPanel = new Panel();
            this.chipPanel.Dock = DockStyle.Fill;
            this.chipPanel.Margin = new Padding(0);

            foreach (ReportChain.IndicatorBand band in this.indicatorBands)
            {
                ModernStatusBadge chip = new ModernStatusBadge();
                chip.Shape = BadgeShape.Rounded;
                chip.Semantic = SemanticKind.Neutral;
                chip.AutoSize = false;
                chip.Text = band.Caption;
                chip.Size = new System.Drawing.Size(this.BandChipWidth(band.Caption), this.Px(BandChipHeight));
                this.chipPanel.Controls.Add(chip);
                this.bandChips.Add(chip);
            }

            this.chipPanel.Resize += delegate { this.LayoutBandChips(); };

            // 가운데 아래 — 모든 묶음의 단계를 첫 단계부터 마지막 단계까지 한 줄로 이은 인디케이터.
            this.stepLine = new ModernStepIndicator();
            this.stepLine.Dock = DockStyle.Fill;
            this.stepLine.Margin = new Padding(0);
            this.stepLine.DisplayMember = ReportChain.StepLabelColumn;
            this.stepLine.StateMember = ReportChain.StepStateColumn;
            this.stepLine.LabelFontSize = 10D;

            layout.Controls.Add(this.chipPanel, 1, 0);
            layout.Controls.Add(this.stepLine, 1, 1);

            // 오른쪽 — 경과 시간.
            if (hasAside)
            {
                this.asidePanel = new PaintPanel();
                this.asidePanel.Dock = DockStyle.Fill;
                this.asidePanel.Margin = new Padding(this.Px(BandGap), 0, 0, 0);
                this.asidePanel.Paint += this.OnAsidePaint;
                layout.Controls.Add(this.asidePanel, 2, 0);
                layout.SetRowSpan(this.asidePanel, 2);
            }

            this.SyncIndicatorWidth();
            this.indicatorHost.Controls.Add(layout);
            card.Controls.Add(this.indicatorHost);
            card.Resize += delegate { this.SyncIndicatorHeight(card); };
            return card;
        }

        // 칩의 폭 — 본문 글꼴 · 장평으로 잰 글자 폭에 좌우 여백을 더한다.
        private int BandChipWidth(string text)
        {
            System.Drawing.Size measured = ScaledTextRenderer.MeasureText(
                    text ?? string.Empty,
                    ModernFonts.Body,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix,
                    ModernTheme.ResolveFontWidthRatio(0d));
            return measured.Width + this.Px(BandChipPadding);
        }

        // 오른쪽 자리(경과 시간)를 둘지 — 단계가 둘 이상일 때.
        private bool HasAside()
        {
            return this.StepCount() > 1;
        }

        private int StepCount()
        {
            int steps = 0;

            foreach (ReportChain.IndicatorBand band in this.indicatorBands)
            {
                steps += band.Steps.Count;
            }

            return steps;
        }

        /// <summary>
        /// 인디케이터의 최소 폭 — 왼쪽(키 · 요약) · 오른쪽(경과 시간) 자리에 단계가 서는 폭(단계마다 78 — 최소 창 폭 1240 에서
        /// 아홉 단계가 가로 스크롤 없이 선다. 그 폭에서 긴 단계 글자는 말줄임이고 온 글자는 툴팁이다)과
        /// 칩마다 제 구간의 첫 단계 위에 서는 폭(<see cref="ChipLineWidth"/>) 중 큰 쪽을 더한다. 건수가 바뀌면 다시 맞추고 칩도 다시 놓는다.
        /// </summary>
        private void SyncIndicatorWidth()
        {
            if (this.indicatorHost == null)
            {
                return;
            }

            int lineWidth = Math.Max(this.Px(this.StepCount() * StepMinWidth), this.ChipLineWidth());
            int minWidth = this.Px(IdentityWidth) + lineWidth + (this.HasAside() ? this.Px(AsideWidth) : 0);

            if (minWidth != this.indicatorMinWidth)
            {
                this.indicatorMinWidth = minWidth;
                this.indicatorHost.AutoScrollMinSize = new System.Drawing.Size(minWidth, 0);

                if (this.indicatorCard != null)
                {
                    this.SyncIndicatorHeight(this.indicatorCard);
                }
            }

            this.LayoutBandChips();
        }

        /// <summary>
        /// 칩마다 제 구간의 첫 단계 위에 서는 단계 줄의 최소 폭 — 단계 한 칸을 78 부터 118(균등 배치의 최대)까지 1 DIP 씩 넓혀 가며 칩을 실제로
        /// 놓아 보고(<see cref="ChipLefts"/>), 그 폭부터 다음 한 칸 후보의 폭까지 모든 px 폭에서 칩이 제자리에 서면(<see cref="ChipsFit"/>) 그 폭을 고른다 —
        /// 단계 노드의 자리를 하나씩 반올림하므로 창을 조금 넓혀도 칩이 제자리에 있는지까지 본다. 118 로도 들지 않으면 칩 사이 간격이 생기고 마지막 칩이
        /// 줄 안에 들 때까지 줄을 넓힌다(칩은 앞 칩 뒤로 밀린다). 건수가 바뀔 때마다 도는 계산이라 배율은 한 번만 읽는다.
        /// </summary>
        private int ChipLineWidth()
        {
            int total = this.StepCount();

            if (total == 0 || this.bandChips.Count == 0)
            {
                return 0;
            }

            int dpi = ScreenDpi.Of(this);
            double scale = dpi / 96d;
            int gap = Scaled(ChipGap, dpi);
            int radius = Scaled(StepNodeRadius, dpi);
            int widest = (int)StepFullWidth;

            for (int cell = StepMinWidth; cell <= widest; cell++)
            {
                int from = LineWidth(cell, total, scale);

                if (this.ChipsFitAll(from, LineWidth(cell + 2, total, scale), scale, gap, radius, true))
                {
                    return from;
                }
            }

            // 118 에서도 들지 않으면 줄을 넓힌다 — 단계가 가운데로 모여 칩의 기준점도 넓힌 폭의 절반만큼 오른쪽으로 가므로,
            // 모자란 폭의 두 배까지 넓힐 수 있다. 모자란 폭은 칩 폭의 합을 넘지 않는다.
            int width = LineWidth(widest, total, scale);
            int window = LineWidth(2, total, scale);
            int limit = width + (2 * this.ChipsWidth(gap)) + window;

            while (width < limit && !this.ChipsFitAll(width, width + window, scale, gap, radius, false))
            {
                width++;
            }

            return width;
        }

        // 100% 기준 길이를 배율(dpi)로 키운다 — Px 와 같은 정수 절삭이다(ScreenDpi.Scale).
        private static int Scaled(int logical, int dpi)
        {
            return logical * dpi / 96;
        }

        // 단계 한 칸이 cell(DIP)인 단계 줄의 폭(px) — 단계 표시는 한 칸을 DIP 정수로 내리므로 올림한다.
        private static int LineWidth(int cell, int total, double scale)
        {
            return (int)Math.Ceiling(cell * total * scale);
        }

        // 칩이 간격을 두고 한 줄에 서는 폭(px).
        private int ChipsWidth(int gap)
        {
            int width = 0;

            foreach (ModernStatusBadge chip in this.bandChips)
            {
                width += chip.Width + gap;
            }

            return width;
        }

        // from 부터 to 앞까지 모든 px 폭에서 칩이 서는지(ChipsFit).
        private bool ChipsFitAll(int from, int to, double scale, int gap, int radius, bool aligned)
        {
            int end = Math.Max(to, from + 1);

            for (int width = from; width < end; width++)
            {
                if (!this.ChipsFit(width, scale, gap, radius, aligned))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 단계 줄의 폭이 <paramref name="width"/>(px)일 때 칩이 서는지 — 앞 칩과 간격을 두고 줄의 오른쪽 끝 안에 든다.
        /// <paramref name="aligned"/> 면 칩마다 제 첫 단계 노드 위에서 노드 반지름까지만 밀리고, 단계가 접히지 않는 폭이어야 한다.
        /// </summary>
        private bool ChipsFit(int width, double scale, int gap, int radius, bool aligned)
        {
            int[] lefts = this.ChipLefts(width, scale, gap, radius);
            int total = this.StepCount();
            int first = 0;
            int previousRight = 0;

            for (int index = 0; index < lefts.Length; index++)
            {
                int chipWidth = this.bandChips[index].Width;

                if ((index > 0 && lefts[index] < previousRight + gap) || lefts[index] + chipWidth > width)
                {
                    return false;
                }

                if (aligned
                        && (StepCenter(first, total, width, scale) < 0
                            || Math.Abs(lefts[index] - ChipHome(first, total, width, scale, radius)) > radius))
                {
                    return false;
                }

                previousRight = lefts[index] + chipWidth;
                first += this.indicatorBands[index].Steps.Count;
            }

            return true;
        }

        /// <summary>
        /// 묶음 이름 칩을 제 구간의 첫 단계 위에 놓는다 — 자리는 <see cref="ChipLefts"/> 가 단계 줄의 폭으로 계산한다.
        /// </summary>
        private void LayoutBandChips()
        {
            if (this.chipPanel == null || this.stepLine == null)
            {
                return;
            }

            int dpi = ScreenDpi.Of(this);
            int[] lefts = this.ChipLefts(this.chipPanel.Width, dpi / 96d, Scaled(ChipGap, dpi), Scaled(StepNodeRadius, dpi));

            for (int index = 0; index < lefts.Length; index++)
            {
                ModernStatusBadge chip = this.bandChips[index];
                chip.Location = new System.Drawing.Point(lefts[index], Math.Max(0, (this.chipPanel.Height - chip.Height) / 2));
            }
        }

        /// <summary>
        /// 단계 줄의 폭이 <paramref name="width"/>(px)일 때 칩마다 왼쪽 끝 — 칩의 왼쪽 끝이 제 구간 첫 단계 노드의 왼쪽 끝이다(<see cref="ChipHome"/>).
        /// 앞 칩과 겹치면 그 뒤로 밀고, 오른쪽 끝을 넘지 않는다. 칩을 놓을 때와 띠의 최소 폭을 정할 때 같은 계산을 쓴다.
        /// </summary>
        private int[] ChipLefts(int width, double scale, int gap, int radius)
        {
            int count = Math.Min(this.bandChips.Count, this.indicatorBands.Count);
            int[] lefts = new int[count];
            int total = this.StepCount();
            int first = 0;
            int previousRight = 0;

            for (int index = 0; index < count; index++)
            {
                int chipWidth = this.bandChips[index].Width;
                int left = ChipHome(first, total, width, scale, radius);
                left = Math.Max(left, index == 0 ? 0 : previousRight + gap);
                left = Math.Max(0, Math.Min(left, width - chipWidth));
                lefts[index] = left;
                previousRight = left + chipWidth;
                first += this.indicatorBands[index].Steps.Count;
            }

            return lefts;
        }

        /// <summary>
        /// 단계 <paramref name="first"/> 노드의 왼쪽 끝(px) — 단계의 자리는 단계 수와 폭으로 계산한다(<see cref="StepCenter"/>).
        /// 단계가 접히는 폭이면 폭을 단계 수로 나눈 자리다.
        /// </summary>
        private static int ChipHome(int first, int total, int width, double scale, int radius)
        {
            int center = StepCenter(first, total, width, scale);

            if (center >= 0)
            {
                return center - radius;
            }

            return total == 0 ? 0 : first * width / total;
        }

        /// <summary>
        /// 단계가 <paramref name="count"/> 개이고 단계 표시의 폭이 <paramref name="width"/>(px)일 때 그 단계 노드의 가운데 x(px).
        /// 단계 표시의 균등 배치 규칙을 그대로 따른 계산이다(<paramref name="scale"/> 은 배율 — 96 DPI 가 1). 폭이 모자라 단계가 접히는 배치이거나 범위 밖이면 -1.
        /// </summary>
        private static int StepCenter(int index, int count, int width, double scale)
        {
            if (count <= 0 || index < 0 || index >= count || width <= 0)
            {
                return -1;
            }

            double available = width / scale;
            double cell = Math.Min(StepFullWidth, Math.Floor(available / count));

            if (cell < StepFoldWidth)
            {
                return -1;
            }

            double center = ((available - (cell * count)) / 2d) + (cell * index) + (cell / 2d);
            return (int)Math.Round(center * scale);
        }

        // 요약 줄 — 첫 줄은 본문색, 나머지는 보조색. 표시 칸이 Hold 면 앞에 자물쇠와 뒤에 Hold, Scrap 이면 뒤에 Scrap 이 붙는다.
        private void OnSummaryPaint(object sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender;
            double ratio = ModernTheme.ResolveFontWidthRatio(0d);

            // 폭은 말줄임 없이 잰다 — 말줄임 표시를 켜고 재면 줄인 글자의 폭이 돌아온다.
            TextFormatFlags measure = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            TextFormatFlags flags = measure | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
            System.Drawing.Color warning = ModernTokenColors.Get("Brush.WarningText", ModernTheme.TextPrimary);
            System.Drawing.Color error = ModernTokenColors.Get("Brush.ErrorText", ModernTheme.TextPrimary);
            int lineHeight = this.Px(SummaryLineHeight);
            int gap = this.Px(6);
            int top = 0;

            if (this.summaryIconFont == null)
            {
                this.summaryIconFont = ModernFonts.CreateIcon(SummaryIconSize);
            }

            for (int index = 0; index < this.summaryLines.Count; index++)
            {
                ReportDefinition.SummaryLine line = this.summaryLines[index];
                int left = 0;

                if (line.Text.Length > 0)
                {
                    if (line.Hold)
                    {
                        System.Drawing.Size icon = TextRenderer.MeasureText(
                                e.Graphics, HoldGlyph, this.summaryIconFont, System.Drawing.Size.Empty, measure);
                        TextRenderer.DrawText(
                                e.Graphics, HoldGlyph, this.summaryIconFont,
                                new System.Drawing.Rectangle(left, top, icon.Width, lineHeight), warning, flags);
                        left += icon.Width + this.Px(4);
                    }

                    string tag = line.Scrap ? ScrapText : line.Hold ? HoldText : string.Empty;
                    int tagWidth = tag.Length == 0 ? 0 : ScaledTextRenderer.MeasureText(tag, ModernFonts.BodyStrong, measure, ratio).Width + gap;
                    int textWidth = Math.Min(
                            ScaledTextRenderer.MeasureText(line.Text, ModernFonts.Body, measure, ratio).Width,
                            Math.Max(0, panel.Width - left - tagWidth));

                    ScaledTextRenderer.DrawText(
                            e.Graphics, line.Text, ModernFonts.Body,
                            new System.Drawing.Rectangle(left, top, textWidth, lineHeight),
                            index == 0 ? ModernTheme.TextPrimary : ModernTheme.TextSecondary, flags, ratio);

                    if (tag.Length > 0)
                    {
                        ScaledTextRenderer.DrawText(
                                e.Graphics, tag, ModernFonts.BodyStrong,
                                new System.Drawing.Rectangle(left + textWidth + gap, top, tagWidth - gap, lineHeight),
                                line.Scrap ? error : warning, flags, ratio);
                    }
                }

                top += lineHeight;
            }
        }

        // 오른쪽 자리 — 경과 시간(설명 한 줄 + 큰 값).
        private void OnAsidePaint(object sender, PaintEventArgs e)
        {
            double ratio = ModernTheme.ResolveFontWidthRatio(0d);
            TextFormatFlags measure = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            TextFormatFlags flags = measure | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
            Panel panel = (Panel)sender;
            int width = panel.Width;
            int top = this.Px(2);

            if (this.StepCount() > 1)
            {
                ScaledTextRenderer.DrawText(
                        e.Graphics, ReportChain.ElapsedCaption(this.indicatorBands), ModernFonts.Body,
                        new System.Drawing.Rectangle(0, top, width, this.Px(16)), ModernTheme.TextSecondary, flags, ratio);
                top += this.Px(18);
                ScaledTextRenderer.DrawText(
                        e.Graphics, this.elapsedText.Length > 0 ? this.elapsedText : NoValueText, ModernFonts.Title,
                        new System.Drawing.Rectangle(0, top, width, this.Px(28)), ModernTheme.TextPrimary, flags, ratio);
            }
        }

        // 직접 그리는 자리 — 깜빡임 없이 그리고 크기가 바뀌면 다시 그린다.
        private sealed class PaintPanel : Panel
        {
            internal PaintPanel()
            {
                this.DoubleBuffered = true;
                this.ResizeRedraw = true;
            }
        }

        /// <summary>
        /// 인디케이터가 가로로 밀릴 만큼 좁으면 스크롤 막대 높이만큼 띠를 키운다 — 단계 글자가 막대에 가리지 않는다.
        /// 띠 자신의 크기 변경에서 맞춘다(안쪽 패널의 크기 변경에서 띠 높이를 바꾸면 띠가 안쪽을 다시 배치하지 않는다).
        /// </summary>
        private void SyncIndicatorHeight(ModernCardPanel card)
        {
            bool scrolling = card.ClientSize.Width - card.Padding.Horizontal < this.indicatorMinWidth;
            int height = this.Px(IndicatorHeight) + (scrolling ? SystemInformation.HorizontalScrollBarHeight : 0);

            if (card.Height != height)
            {
                card.Height = height;
            }
        }

        private Panel BuildMainZone()
        {
            Panel zone = new Panel();
            zone.Dock = DockStyle.Fill;

            ModernCardPanel card = new ModernCardPanel();
            card.Dock = DockStyle.Fill;
            card.BackColor = ModernTheme.Surface;
            card.Padding = new Padding(this.Px(8));

            this.grid = new ModernDataGrid();
            this.grid.Dock = DockStyle.Fill;
            this.grid.AllowColumnFilters = true;
            this.grid.AutoFitColumns = true;
            this.grid.EmptyText = this.definition.EmptyText;
            this.grid.ExportSheetName = this.definition.ExportSheetName;
            this.grid.ExportFileNamePrefix = this.definition.ExportFilePrefix;
            this.grid.ShowStatusBar = true;
            this.grid.StatusCountFormat = CountFormat;

            if (this.definition.KeyMember.Length > 0)
            {
                this.grid.RowKeyMember = this.definition.KeyMember;
            }

            // 병합 키 — 정의에 적었을 때만. 그 키가 같은 행 안에서 값이 같은 칸이 합쳐지고, 합친 칸을 누르면 그 덩어리의 줄이 하이라이트된다.
            this.grid.MergeKeyMember = this.definition.MergeKeyMember;

            // 묶음 경계 세로선 — 묶음(Band)이 바뀌는 자리에 머리글 아래부터 마지막 줄까지 선이 선다. 묶음이 없는 리포트에서는 아무것도 그리지 않는다.
            this.grid.ShowHeaderGroupLines = true;
            this.grid.SelectionChanged += this.OnGridSelectionChanged;
            this.grid.ColumnFiltersChanged += this.OnColumnFiltersChanged;

            card.Controls.Add(this.grid);
            zone.Controls.Add(card);
            this.gridCard = card;
            return zone;
        }

        private void LayoutConditions()
        {
            if (this.definition == null || this.conditionArea == null || this.buttonArea == null || this.searchCard == null)
            {
                return;
            }

            this.buttonArea.SetBounds(
                    this.searchCard.ClientSize.Width - this.searchCard.Padding.Right - this.buttonArea.Width,
                    this.searchCard.Padding.Top,
                    this.buttonArea.Width,
                    this.buttonArea.Height);

            if (this.collapsed)
            {
                this.conditionArea.Visible = false;
                this.lblSummary.Visible = true;
                this.lblSummary.SetBounds(
                        this.searchCard.Padding.Left, this.searchCard.Padding.Top + this.Px(4),
                        Math.Max(0, this.searchCard.ClientSize.Width - this.searchCard.Padding.Horizontal - this.buttonArea.Width - this.Px(ConditionGap)),
                        this.Px(FieldHeight));
                int collapsedHeight = this.Px(RowHeight) + this.searchCard.Padding.Vertical;

                if (this.searchCard.Height != collapsedHeight)
                {
                    this.searchCard.Height = collapsedHeight;
                }

                return;
            }

            this.lblSummary.Visible = false;
            this.conditionArea.Visible = true;

            int fullWidth = this.conditionArea.ClientSize.Width;
            // 첫 줄은 버튼 자리 앞에서 끝난다 — 맨 앞 버튼(접기)이 여백을 가진 아이콘 단추라 버튼 사이 간격(8)만 띄운다.
            int available = fullWidth - this.buttonArea.Width - this.Px(ButtonGap);
            int x = 0;
            int y = this.Px(4);
            int rows = 1;

            // 라벨 배치는 한 줄에 놓는 조회 띠의 규격(SearchBandLayout.AttachFitted)과 같다 — 라벨 칸이 조건마다 제 글자 폭이라
            // 라벨과 편집기 사이가 비지 않고 조건이 한 줄에 더 들어간다. 글자 정렬(두 줄 라벨의 위 · 아래)은 정의가 고른다.
            // 체크 상자는 라벨 칸 안에 서고(오른쪽 정렬이면 글자 바로 왼쪽), 위 작은 글씨가 있는 라벨은 글자가 다 보이는 높이로 줄 가운데에 놓는다.
            HorizontalAlignment align = this.definition.LabelAlignment;
            int fieldHeight = this.Px(FieldHeight);

            foreach (ReportCondition condition in this.primaryConditions)
            {
                int labelWidth = this.LabelWidthOf(condition);
                int width = labelWidth + this.Px(LabelGap + condition.EditorWidth);

                if (x > 0 && x + width > available)
                {
                    x = 0;
                    y += this.Px(RowHeight);
                    rows++;
                    available = fullWidth;
                }

                ModernLabel label = condition.Label;
                label.TextAlignment = align;
                label.TopLabelAlignment = align;
                label.BottomLabelAlignment = align;

                int labelHeight = Math.Max(fieldHeight, label.MeasureTextHeight());
                int labelLeft = x;

                if (condition.Lead != null)
                {
                    int checkWidth = this.Px(condition.LeadWidth);
                    int checkHeight = this.Px(LeadHeight);
                    int checkLeft = x;

                    if (align == HorizontalAlignment.Right)
                    {
                        int textWidth = Math.Min(label.MeasureTextWidth(), labelWidth - checkWidth - this.Px(LabelGap));
                        checkLeft = Math.Max(x, x + labelWidth - textWidth - this.Px(LabelGap) - checkWidth);
                    }

                    condition.Lead.SetBounds(checkLeft, y + (fieldHeight - checkHeight) / 2, checkWidth, checkHeight);
                    labelLeft = checkLeft + checkWidth + this.Px(LabelGap);
                }

                label.SetBounds(labelLeft, y + (fieldHeight - labelHeight) / 2, Math.Max(0, x + labelWidth - labelLeft), labelHeight);
                condition.Editor.SetBounds(x + labelWidth + this.Px(LabelGap), y, this.Px(condition.EditorWidth), fieldHeight);
                x += width + this.Px(ConditionGap);
            }

            if (this.btnConditions.Visible)
            {
                int toggleWidth = this.Px(ButtonWidth);

                if (x > 0 && x + toggleWidth > available)
                {
                    x = 0;
                    y += this.Px(RowHeight);
                    rows++;
                    available = fullWidth;
                }

                this.btnConditions.SetBounds(x, y, toggleWidth, this.Px(FieldHeight));
                x += toggleWidth + this.Px(ConditionGap);
            }

            bool chipRowStarted = this.primaryConditions.Count == 0 && !this.btnConditions.Visible;

            for (int index = 0; index < this.chips.Count; index++)
            {
                if (!this.chips[index].Visible)
                {
                    continue;
                }

                int chipWidth = this.chips[index].GetPreferredSize(System.Drawing.Size.Empty).Width;
                int pairWidth = chipWidth + this.Px(ChipClearWidth);

                if (!chipRowStarted || (x > 0 && x + pairWidth > available))
                {
                    x = 0;
                    y += this.Px(RowHeight);
                    rows++;
                    chipRowStarted = true;
                    available = fullWidth;
                }

                int chipY = y + (this.Px(FieldHeight) - this.Px(ChipHeight)) / 2;
                this.chips[index].SetBounds(x, chipY, chipWidth, this.Px(ChipHeight));
                this.chipClears[index].SetBounds(x + chipWidth, chipY, this.Px(ChipClearWidth), this.Px(ChipHeight));
                x += pairWidth + this.Px(ChipGap);
            }

            int height = rows * this.Px(RowHeight) + this.searchCard.Padding.Vertical;

            if (this.searchCard.Height != height)
            {
                this.searchCard.Height = height;
            }
        }

        // 라벨 칸은 조건마다 제 글자 폭이다(체크 상자가 있으면 그 폭 + 8 포함) — 라벨 앞이 비지 않는다
        // (2026-11-21 사용자 "라벨 쪽에 공백을 줄이고 … 한 줄에 나오지 않나"). 서랍의 라벨 칸은 88 그대로다.
        private int LabelWidthOf(ReportCondition condition)
        {
            int lead = condition.Lead == null ? 0 : this.Px(condition.LeadWidth + LabelGap);
            return lead + condition.Label.MeasureTextWidth();
        }

        private void RefreshChips()
        {
            if (this.chips.Count != this.drawerConditions.Count)
            {
                return;
            }

            int valued = 0;

            for (int index = 0; index < this.chips.Count; index++)
            {
                ReportCondition condition = this.drawerConditions[index];
                bool shown = condition.HasValue;

                if (shown)
                {
                    valued++;
                    this.chips[index].Text = (condition.Caption + " " + condition.ValueText).Trim();
                }

                this.chips[index].Visible = shown;
                this.chipClears[index].Visible = shown;
            }

            this.btnConditions.BadgeCount = valued;
            this.lblSummary.Text = this.SummaryText();
            this.LayoutConditions();
        }

        private string SummaryText()
        {
            List<string> parts = new List<string>();

            foreach (ReportCondition condition in this.definition.Conditions)
            {
                if (condition.HasValue)
                {
                    parts.Add((condition.Caption + " " + condition.ValueText).Trim());
                }
            }

            return parts.Count == 0 ? "No conditions" : string.Join("  ·  ", parts.ToArray());
        }

        private void OnCollapseClick(object sender, EventArgs e)
        {
            this.collapsed = !this.collapsed;
            this.btnCollapse.IconGlyph = this.collapsed ? ExpandGlyph : CollapseGlyph;

            if (this.collapsed)
            {
                this.HideDrawer();
                this.lblSummary.Text = this.SummaryText();
            }

            this.LayoutConditions();
        }

        private void OnConditionsClick(object sender, EventArgs e)
        {
            if (this.drawer == null || this.drawer.ConsumeSuppressedToggle())
            {
                return;
            }

            if (this.drawer.Visible)
            {
                this.drawer.HideDrawer(true);
            }
            else
            {
                this.OpenDrawer(null);
            }
        }

        private void OpenDrawer(ReportCondition focus)
        {
            if (this.drawer != null)
            {
                this.drawer.ShowBelow(this.btnConditions, focus);
            }
        }

        private void HideDrawer()
        {
            if (this.drawer != null)
            {
                this.drawer.HideDrawer(true);
            }
        }

        private void OnHostChanged(object sender, EventArgs e)
        {
            if (this.drawer != null)
            {
                this.drawer.HideFromOutside();
            }
        }

        private void WatchHostForDrawer()
        {
            if (this.drawer == null)
            {
                return;
            }

            foreach (Form host in this.DrawerHosts())
            {
                host.Activated += this.OnHostChanged;
                host.LocationChanged += this.OnHostChanged;
                host.Resize += this.OnHostChanged;
            }
        }

        private void UnwatchHostForDrawer()
        {
            if (this.drawer == null)
            {
                return;
            }

            foreach (Form host in this.DrawerHosts())
            {
                host.Activated -= this.OnHostChanged;
                host.LocationChanged -= this.OnHostChanged;
                host.Resize -= this.OnHostChanged;
            }
        }

        private List<Form> DrawerHosts()
        {
            List<Form> hosts = new List<Form>();
            hosts.Add(this);

            Form top = this.TopLevelControl as Form;

            if (top != null && top != this)
            {
                hosts.Add(top);
            }

            return hosts;
        }

        private void UpdateSearchState()
        {
            if (this.btnRefresh != null && this.definition != null)
            {
                this.btnRefresh.Enabled = this.definition.RequiredComplete();
            }
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            // 사용자가 누른 조회 — 머리글 정렬을 푼다(2026-11-25).
            this.CancelLink();
            this.ClearSortsForSearch();

            // 후보를 못 받았으면(바탕 조건 기록이 비어 있다) 여기서 다시 받는다 — 받았으면 아무 일도 없다.
            this.SyncCandidates();
            this.ExecuteSearch();
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            // 사용자가 누른 Reset — 조건과 함께 머리글 정렬도 푼다(2026-11-25).
            this.CancelLink();
            this.ClearGridSorts();

            foreach (ReportCondition condition in this.definition.Conditions)
            {
                condition.ApplyDefault();
            }

            if (this.definition.CandidatePicker != null)
            {
                this.definition.CandidatePicker.Reset();
            }

            // 칸 필터를 푼다 — 집계는 조회를 기다리지 않고 바로 맞춘다.
            this.grid.ClearColumnFilters();
            this.RefreshCounts();
            this.UpdateSearchState();
            this.RefreshChips();
            this.SyncCandidates();
            this.ExecuteSearch();
        }

        /// <summary>
        /// 후보 콤보의 바탕 조건(기간 등)이 바뀌었으면 그 자리에서 두 콤보를 비우고 잠근 뒤, 잠깐 모아 후보를 다시 받는다.
        /// 받는 중에 조건이 또 바뀌면 앞선 응답은 버린다 — 새 조건과 이전 선택이 함께 조회에 실리지 않는다.
        /// </summary>
        private void SyncCandidates()
        {
            ReportCandidates candidates = this.definition == null ? null : this.definition.CandidatePicker;

            if (candidates == null)
            {
                return;
            }

            string basis = this.definition.BasisKey();

            if (string.Equals(basis, this.candidateBasis, StringComparison.Ordinal))
            {
                return;
            }

            this.candidateBasis = basis;
            this.candidateTicket++;
            candidates.Lock();
            this.RefreshChips();
            this.Debounce(CandidateQueue, CandidateDelayMs, new MethodInvoker(this.LoadCandidates));
        }

        private async void LoadCandidates()
        {
            ReportCandidates candidates = this.definition.CandidatePicker;
            int ticket = this.candidateTicket;
            RequestParameters parameters = this.definition.BasisParameters();

            LoadOutcome<DataTable> outcome = await this.FetchAsync(ChannelCandidates, () => this.RequestCandidates(parameters), true);

            if (!outcome.IsCurrent || ticket != this.candidateTicket)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.candidateBasis = null;
                candidates.Apply(null);
                return;
            }

            candidates.Apply(outcome.Value);
        }

        private async void ExecuteSearch()
        {
            if (this.definition == null || !this.definition.RequiredComplete())
            {
                return;
            }

            RequestParameters parameters = this.definition.Parameters();
            RequestParameters basis = this.definition.BasisParameters();
            int ticket = ++this.searchTicket;
            LoadOutcome<DataTable> outcome;

            if (this.definition.CandidatePicker != null)
            {
                this.definition.CandidatePicker.MarkApplied();
            }

            // 덮개는 조회마다 제 것을 쥔다 — 연결을 버릴 때 진행 중인 조회의 덮개를 먼저 놓을 수 있고, 늦게 끝난 조회가 남의 덮개를 건드리지 않는다.
            IDisposable cover = this.Busy(LoadingText, this.definition.Title);
            this.searchCovers.Add(cover);

            try
            {
                outcome = await this.FetchAsync(ChannelReport, () => this.RequestReport(parameters));
            }
            finally
            {
                this.searchCovers.Remove(cover);
                cover.Dispose();
            }

            if (!outcome.IsCurrent)
            {
                return;
            }

            // 이 응답이 지금 연결이 보낸 조회의 것이면 묶은 뒤 줄을 고르게 한다 — 연결은 여기서 끝난다.
            bool linked = ticket == this.linkSearch;
            Func<bool> focus = linked ? this.linkFocus : null;
            string notice = linked ? this.linkNotice : null;

            if (linked)
            {
                this.linkSearch = 0;
                this.linkFocus = null;
                this.linkNotice = null;
            }

            if (outcome.Failure != null)
            {
                this.appliedConditions = null;
                this.BindReport(null);
                return;
            }

            this.appliedConditions = basis;

            if (linked)
            {
                // 연결로 온 줄이 가려지지 않게 — 응답을 묶는 이 자리에서 정렬과 칸 필터를 푼다(기다리는 동안의 목록은 건드리지 않는다).
                this.ClearGridSorts();
                this.grid.ClearColumnFilters();
            }

            this.BindReport(outcome.Value);

            if (focus != null && !focus() && !string.IsNullOrEmpty(notice))
            {
                this.HoldNotice(notice);
            }
        }

        /// <summary>연결의 조건을 화면에 넣고 그 조회를 한 번 보낸다 — 바탕 조건은 넘겨받은 값으로, 후보 콤보 둘은 기간이 같아도 비운다.</summary>
        private void StartLink()
        {
            RequestParameters conditions = this.linkConditions;
            this.linkConditions = null;
            this.settingConditions = true;

            try
            {
                foreach (ReportCondition condition in this.definition.Conditions)
                {
                    if (condition.IsBasis)
                    {
                        condition.ApplyValues(conditions);
                    }
                    else
                    {
                        condition.Clear();
                    }
                }

                if (this.definition.CandidatePicker != null)
                {
                    this.definition.CandidatePicker.Reset();
                }
            }
            finally
            {
                this.settingConditions = false;
            }

            this.UpdateSearchState();
            this.RefreshChips();
            this.SyncCandidates();

            // 진행 중이던 조회의 덮개는 여기서 놓는다 — 그 응답은 아래 조회가 낡은 것으로 만든다.
            this.ReleaseSearchCovers();

            int before = this.searchTicket;
            this.ExecuteSearch();

            if (this.searchTicket == before)
            {
                // 필수 조건이 비어 조회가 나가지 않았다 — 연결은 여기서 끝난다.
                this.linkFocus = null;
                this.linkNotice = null;
                return;
            }

            this.linkSearch = this.searchTicket;
        }

        /// <summary>
        /// 연결을 버린다 — 사용자의 조건 변경 · 스스로 하는 조회(Refresh · Reset · Enter · 후보 선택) · 새 연결이 부른다.
        /// 기다리던 줄 선택과 보류한 알림을 버리고, 연결의 조회가 아직 응답 전이면 그 응답이 목록을 바꾸지 않게 채널을 폐기하고 덮개를 놓는다.
        /// </summary>
        private void CancelLink()
        {
            bool waiting = this.linkSearch != 0;
            this.linkConditions = null;
            this.linkFocus = null;
            this.linkNotice = null;
            this.linkSearch = 0;
            this.HoldNotice(null);

            if (waiting)
            {
                this.InvalidateChannel(ChannelReport);
                this.ReleaseSearchCovers();
            }
        }

        private void ReleaseSearchCovers()
        {
            IDisposable[] covers = this.searchCovers.ToArray();
            this.searchCovers.Clear();

            foreach (IDisposable cover in covers)
            {
                cover.Dispose();
            }
        }

        /// <summary>연결의 못 찾음 알림 — 화면이 보이고 창이 최소화가 아닐 때 띄우고, 아니면 다시 보일 때까지 들고 있는다. null 이면 들고 있던 것을 버린다.</summary>
        private void HoldNotice(string text)
        {
            this.heldNotice = text ?? string.Empty;
            this.ShowHeldNotice();
        }

        private void ShowHeldNotice()
        {
            if (this.heldNotice.Length == 0)
            {
                this.WatchNoticeWindow(null);
                return;
            }

            Form window = this.TopLevelControl as Form;
            bool minimized = this.WindowState == FormWindowState.Minimized
                    || (window != null && window.WindowState == FormWindowState.Minimized);

            if (!this.Visible || minimized)
            {
                this.WatchNoticeWindow(window);
                return;
            }

            this.WatchNoticeWindow(null);
            string text = this.heldNotice;
            this.heldNotice = string.Empty;
            this.ShowWarningMessage(text);
        }

        private void RetryHeldNotice()
        {
            if (this.heldNotice.Length > 0 && this.Visible && this.IsHandleCreated)
            {
                this.BeginInvoke(new MethodInvoker(this.ShowHeldNotice));
            }
        }

        // 알림을 들고 있는 동안만 호스트 창의 크기 변화(최소화에서 복원)를 본다 — 띄우거나 버리거나 닫힐 때 푼다.
        private void WatchNoticeWindow(Form window)
        {
            if (object.ReferenceEquals(this.noticeWindow, window))
            {
                return;
            }

            if (this.noticeWindow != null)
            {
                this.noticeWindow.Resize -= this.OnNoticeWindowResize;
            }

            this.noticeWindow = window;

            if (window != null)
            {
                window.Resize += this.OnNoticeWindowResize;
            }
        }

        private void OnNoticeWindowResize(object sender, EventArgs e)
        {
            this.RetryHeldNotice();
        }

        private void BindReport(DataTable rows)
        {
            if (rows != null)
            {
                this.definition.Prepare(rows);
                this.PrepareRows(rows);
                rows.AcceptChanges();
            }

            // 그리드에는 이 폼만 쓰는 뷰를 붙인다 — 칸 필터는 뷰에 걸리므로 받은 표(와 그 기본 뷰)는 그대로 남는다.
            // 받은 표는 값 필터 원천(= 엑셀 내보내기 대상)에 넣어, 걸러 봐도 필터 후보와 엑셀은 받은 행 전체다. 조회 실패 때는 둘 다 비운다.
            // 엑셀 칸은 화면 칸 그대로다.
            this.reportData = rows;
            this.grid.FilterValueSource = rows;

            // 목록 표를 만드는 리포트는 그리드에 그 표를 붙인다 — 받은 표는 위 값 필터 원천 · 엑셀 · 집계에 그대로 남는다.
            this.listData = rows == null ? null : this.ListRows(rows);

            // 화면 칸을 고른 리포트는 엑셀만 정의대로 만든 칸 전부로 내보낸다(2026-12-02) — 화면은 고른 칸, 엑셀은 응답 칸 그대로.
            this.grid.ExportColumns = this.definition.HasScreenColumns ? this.definition.BuildColumns(rows).ToArray() : null;
            DataView view = null;

            if (this.listData != null)
            {
                view = new DataView(this.listData);
            }
            else if (rows != null)
            {
                view = new DataView(rows);
            }

            this.grid.DataSource = view;
            this.RefreshCounts();

            this.ApplyIndicators(this.grid.SelectedItem as DataRowView);
        }

        private void OnColumnFiltersChanged(object sender, EventArgs e)
        {
            this.RefreshCounts();
        }

        /// <summary>
        /// 집계 — 묶음 칩의 행 수와 상태바의 집계(Key 고유 수 · 실패 행 수)를 칸 필터를 통과한 행으로 센다.
        /// 상태바는 행 수 뒤에 한 줄로 잇는다(`23 rows · Requests 8 · FAIL 2`).
        /// </summary>
        private void RefreshCounts()
        {
            List<DataRow> shown = this.VisibleRows();
            Dictionary<string, int> stages = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (DataRow row in shown)
            {
                string stage = ReportChain.BandOf(row);
                int count;
                stages.TryGetValue(stage, out count);
                stages[stage] = count + 1;
            }

            for (int index = 0; index < this.bandChips.Count && index < this.indicatorBands.Count; index++)
            {
                string caption = this.indicatorBands[index].Caption;
                ModernStatusBadge chip = this.bandChips[index];
                int count;
                stages.TryGetValue(caption, out count);
                chip.Text = count > 0 ? caption + " " + count.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : caption;
                chip.Width = this.BandChipWidth(chip.Text);
            }

            this.SyncIndicatorWidth();

            // 목록 표를 붙인 리포트는 그리드 줄 수가 아니라 칸 필터를 통과한 받은 줄 수를 행 수로 적는다(완성 글자로 넘긴다).
            string rowsText = this.listData == null
                    ? CountFormat
                    : string.Format(System.Globalization.CultureInfo.InvariantCulture, CountFormat, shown.Count);
            this.grid.StatusCountFormat = rowsText + this.definition.CountSummary(this.reportData, shown);
            this.grid.StatusText = string.Empty;
            this.OnRowsShown(shown);
        }

        private List<DataRow> VisibleRows()
        {
            List<DataRow> rows = new List<DataRow>();

            if (this.reportData == null)
            {
                return rows;
            }

            foreach (DataRow row in this.reportData.Rows)
            {
                if (row.RowState != DataRowState.Deleted && this.grid.MatchesColumnFilters(row))
                {
                    rows.Add(row);
                }
            }

            return rows;
        }

        private void OnGridSelectionChanged(object sender, EventArgs e)
        {
            this.ApplyIndicators(this.grid.SelectedItem as DataRowView);
        }

        private void ApplyIndicators(DataRowView selected)
        {
            if (this.lblKey == null)
            {
                return;
            }

            DataRow row = selected == null ? null : selected.Row;
            this.lblKey.Text = this.definition.KeyText(row);
            this.stepLine.DataSource = this.definition.Chain.Indicator(this.indicatorBands, row);
            this.summaryLines = this.definition.SummaryOf(row);
            this.elapsedText = this.definition.Chain.Elapsed(this.indicatorBands, row);
            this.summaryPanel.Invalidate();

            if (this.asidePanel != null)
            {
                this.asidePanel.Invalidate();
            }
        }
    }
}
