using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Data;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Reporting
{
    /// <summary>
    /// 리포트 정의 — 리포트가 적는 것은 제목 · 행 키 · 조건 · 리포트 엔티티 · 작업 · 판정 · 표시 · 병합 키 · 화면 칸 · 요약뿐이다.
    /// 그리드에는 리포트 엔티티에 선언한 칸만 선언 순서대로 서고(응답에만 있는 칸은 보이지 않는다), 묶음 이름은 칸의 <c>Band</c> 표시다
    /// (엔티티가 잠글 때 뒤따르는 칸이 이어받는다). **묶음이 곧 단계다** — 한 줄이 왼쪽에서 오른쪽으로 읽히는 진행 행(<see cref="ReportChain"/>)이고,
    /// 화면이 단계를 추리지 않는다(2026-11-20). 공통 컨트롤(그리드 · 단계 표시)에 있는 기능만 쓴다(2026-11-22).
    /// 집계는 적지 않는다 — 상태바에 Key 첫 칸의 고유 수와 실패 행 수(판정을 적었을 때)가 붙는다.
    /// </summary>
    public sealed class ReportDefinition
    {
        private const string NoValueText = "-";
        private const string Separator = " · ";
        private const string KeyCountFallback = "Rows";
        private const string FlowArrow = " \u2192 ";

        private readonly List<ReportCondition> conditions = new List<ReportCondition>();
        private readonly List<EntityDefinition> bandEntities = new List<EntityDefinition>();
        private string mergeKeyMember = string.Empty;
        private readonly List<SummarySpec> summaries = new List<SummarySpec>();
        private readonly List<string> hidden = new List<string>();
        private readonly ReportChain chain = new ReportChain();
        private ReportCandidates candidates;
        private Field[] keyFields = new Field[0];
        private Func<GridColumns, GridColumns> decorate;
        private Func<GridColumns, GridColumns> screenColumns;

        public ReportDefinition()
        {
            this.Title = string.Empty;
            this.Environment = string.Empty;
            this.EmptyText = "No rows";
            this.ExportSheetName = "Report";
            this.ExportFilePrefix = "Report";
            this.SearchOnOpen = true;
            this.Collapsible = true;
            this.CountFailedRows = true;
            this.ShowIndicator = true;
            this.LabelAlignment = System.Windows.Forms.HorizontalAlignment.Left;
        }

        /// <summary>
        /// 상태바의 실패 행 수(2026-12-02) — 판정 칸 중 하나라도 실패인 행 수(<c>FAIL n</c>)를 상태바에 붙일지. 기본 켜짐.
        /// 실패를 종류별로 따로 보이는 리포트는 끈다(합친 수가 그 구분을 흐린다).
        /// </summary>
        public bool CountFailedRows { get; set; }

        /// <summary>
        /// 위 요약 띠(고른 행의 키 · 요약 줄 · 단계 인디케이터 · 경과 시간)를 둘지(2026-12-02). 기본 켜짐(일시 칸이 있을 때만 선다).
        /// 끄면 조회 띠 아래가 바로 그리드다(리포트 판이 있으면 그 판) — 단계를 제 판 · 목록으로 보이는 리포트(Request Flow)에서 끈다.
        /// </summary>
        public bool ShowIndicator { get; set; }

        /// <summary>
        /// 화면 칸(2026-12-02) — 정의대로 만든 칸 전부(<c>Bands</c> · <c>Job</c> · <c>Judge</c> 꾸밈까지 끝난 칸 = 엑셀 칸)를 받아 화면에 놓을 칸을
        /// 돌려준다. 적으면 그리드는 돌려준 칸만 보이고 엑셀은 칸 전부를 내보낸다(그리드의 <c>ExportColumns</c>). 화면이 채우는 보조 칸은
        /// <c>GridColumns.Add</c> 로 더하고 리포트의 <c>PrepareRows</c> 에서 표에 만든다. 칸 필터 · 복사 · 찾기는 화면 칸 기준이다.
        /// **적지 않으면 화면 칸 = 엑셀 칸이다.**
        /// </summary>
        public ReportDefinition ScreenColumns(Func<GridColumns, GridColumns> screen)
        {
            this.screenColumns = screen;
            return this;
        }

        internal bool HasScreenColumns
        {
            get { return this.screenColumns != null; }
        }

        // 그리드에 놓을 칸 — 화면 칸을 적었으면 칸 전부에서 고른 것, 아니면 칸 전부.
        internal GridColumns BuildScreenColumns(DataTable table)
        {
            GridColumns all = this.BuildColumns(table);
            return this.screenColumns == null ? all : this.screenColumns(all);
        }

        /// <summary>
        /// 조회 띠 라벨의 정렬 — 기본 왼쪽. 오른쪽이면 라벨이 제 칸 안에서 편집기에 붙고, 체크 달린 기간의 체크 상자도 라벨 글자 바로 왼쪽에 붙는다
        /// (조회 띠 규격 <c>SearchBandLayout</c> 의 오른쪽 정렬과 같다 — Lot Management).
        /// </summary>
        public System.Windows.Forms.HorizontalAlignment LabelAlignment { get; set; }

        public string Title { get; set; }

        public string Environment { get; set; }

        public string EmptyText { get; set; }

        public string ExportSheetName { get; set; }

        public string ExportFilePrefix { get; set; }

        public bool SearchOnOpen { get; set; }

        public bool Collapsible { get; set; }

        /// <summary>
        /// 분할 레일의 머리글 — 줄마다 한 글자씩 띄어 적는다(예: <c>W C L</c>). 레일은 그리드 맨 왼쪽의 좁은 그림 칸이고 묶음 이름이 없다.
        /// 줄(<see cref="RailLane"/>)이나 행 점(<see cref="RailLeaf"/>)을 적었을 때만 선다.
        /// </summary>
        public string RailCaption
        {
            get { return this.chain.RailCaption; }
            set { this.chain.RailCaption = value; }
        }

        internal IList<ReportCondition> Conditions
        {
            get { return this.conditions; }
        }

        internal ReportCandidates CandidatePicker
        {
            get { return this.candidates; }
        }

        internal ReportChain Chain
        {
            get { return this.chain; }
        }

        internal string KeyMember
        {
            get
            {
                List<string> names = new List<string>();

                foreach (Field field in this.keyFields)
                {
                    names.Add(field.Name);
                }

                return string.Join(",", names.ToArray());
            }
        }

        public ReportDefinition Key(params Field[] fields)
        {
            this.keyFields = fields ?? new Field[0];
            return this;
        }

        public ReportCondition.DateRangeCondition DateRange(string caption, Field fromField, Field toField)
        {
            ReportCondition.DateRangeCondition condition = new ReportCondition.DateRangeCondition(caption, fromField, toField);
            this.conditions.Add(condition);
            return condition;
        }

        public ReportCondition.TextCondition Text(string caption, Field field)
        {
            ReportCondition.TextCondition condition = new ReportCondition.TextCondition(caption, field);
            this.conditions.Add(condition);
            return condition;
        }

        public ReportCondition.CodesCondition Codes(string caption, Field field, DataTable options)
        {
            ReportCondition.CodesCondition condition = new ReportCondition.CodesCondition(caption, field, options);
            this.conditions.Add(condition);
            return condition;
        }

        public ReportCondition.CheckCondition Check(string caption, Field field)
        {
            ReportCondition.CheckCondition condition = new ReportCondition.CheckCondition(caption, field);
            this.conditions.Add(condition);
            return condition;
        }

        /// <summary>
        /// 쳐서 고르는 콤보 조건 하나 — 조회 띠에 늘 보인다. 라벨은 따로 적지 않고 칸 선언(캡션 · 위 작은 글씨)에서 읽는다.
        /// 폭(<c>Width</c>) · 빈 콤보의 안내 글자(<c>Placeholder</c>)를 이어 적고, 둘을 <see cref="Candidates"/> 로 짝짓는다.
        /// </summary>
        public ReportCondition.PickCondition Pick(Field field)
        {
            ReportCondition.PickCondition condition = new ReportCondition.PickCondition(field).Primary();
            this.conditions.Add(condition);
            return condition;
        }

        /// <summary>
        /// 후보 콤보 쌍 — <see cref="Pick"/> 으로 만든 서로 거르는 콤보 둘(자식, 부모)을 짝짓는다. 조회 띠에는 <c>Pick</c> 을 부른 순서대로 선다.
        /// 자식을 고르면 그 자식의 부모가 채워지고, 부모를 고르면 자식 후보가 그 부모 것만 남는다(예: 자식 Request Serial No · 부모 Lot Id).
        /// 후보는 <c>RequestCandidates</c> 가 (자식, 부모) 쌍의 표로 돌려주고, 다른 조건이 바뀌면 다시 받는다. 리포트 하나에 한 쌍이다.
        /// </summary>
        public ReportDefinition Candidates(ReportCondition.PickCondition child, ReportCondition.PickCondition parent)
        {
            this.candidates = child == null || parent == null ? null : new ReportCandidates(child, parent);
            return this;
        }

        /// <summary>
        /// 리포트 엔티티 — 보통 한 장(응답 표 하나 = 엔티티 하나). 선언된 칸 중 응답에 있는 것만 선언 순서대로 들어가고,
        /// 2단 머리는 칸의 <c>Band</c> 표시 이름이 처음 나온 순서대로 선다. 둘 이상 적으면 적은 순서대로 이어 붙는다.
        /// </summary>
        public ReportDefinition Bands(params EntityDefinition[] entities)
        {
            foreach (EntityDefinition entity in entities ?? new EntityDefinition[0])
            {
                if (entity != null && !this.bandEntities.Contains(entity))
                {
                    this.bandEntities.Add(entity);
                }
            }

            return this;
        }

        /// <summary>
        /// 작업 — 작업준비 · 작업시작 · 작업종료 세 일시가 한 작업임을 알린다. 화면에서는 준비 칸의 자리에 **칸 하나**로 보인다:
        /// 머리글은 <paramref name="name"/>, 값은 종료 → 시작 → 준비 순으로 값이 있는 상태와 그 일시(<c>Job Start 2026-11-22 08:30</c>)다.
        /// 시작은 강조색 알약 + 도는 테두리, 준비는 옅은 파란 알약, 종료는 글자다. 인디케이터에서도 단계 하나다.
        /// 정렬 · 필터 · 찾기 · 엑셀은 그 칸의 글자 그대로다(정렬은 일시순이 아니라 글자순). 세 일시 칸은 화면에도 엑셀에도 나가지 않는다.
        /// </summary>
        public ReportDefinition Job(string name, Field prep, Field start, Field end)
        {
            this.chain.AddJob(name, prep, start, end);
            return this;
        }

        /// <summary>작업 — 이름을 적지 않으면 준비 칸의 묶음(<c>Band</c>) 이름이 작업 이름이다.</summary>
        public ReportDefinition Job(Field prep, Field start, Field end)
        {
            return this.Job(prep == null ? string.Empty : prep.BandSetting, prep, start, end);
        }

        /// <summary>
        /// 판정 칸 — 값이 <paramref name="failValue"/> 인 칸은 빨간 알약이고, 그런 칸이 하나라도 있는 행이 상태바 집계의 실패 행이다.
        /// 그 밖의 값은 글자로 보인다.
        /// </summary>
        public ReportDefinition Judge(string failValue, params Field[] fields)
        {
            this.chain.SetJudges(failValue, fields);
            return this;
        }

        /// <summary>
        /// 고른 행의 요약 한 줄 — 인디케이터 띠 왼쪽, 행 키 글자 아래에 적은 순서대로 선다. 칸들의 값을 <c> · </c> 로 잇고 빈 값은 건너뛴다.
        /// 표시 칸(<see cref="Mark"/> 의 Id 칸)이 Hold 면 앞에 자물쇠와 뒤에 <c>Hold</c>, Scrap 이면 뒤에 <c>Scrap</c> 이 붙는다.
        /// </summary>
        public ReportDefinition Summary(params Field[] fields)
        {
            this.summaries.Add(new SummarySpec(string.Empty, fields ?? new Field[0], false));
            return this;
        }

        /// <summary>
        /// 고른 행의 요약 한 줄(옮김) — <c>&lt;이름&gt; &lt;앞 값&gt; → &lt;뒤 값&gt;</c>(예: <c>FOUP F-B1-004 → F-P1-004</c>).
        /// 뒤 값이 비면 앞 값만, 둘 다 비면 그 줄은 비어 있다.
        /// </summary>
        public ReportDefinition SummaryFlow(string caption, Field from, Field to)
        {
            this.summaries.Add(new SummarySpec(caption ?? string.Empty, new[] { from, to }, true));
            return this;
        }

        internal int SummaryLineCount
        {
            get { return this.summaries.Count; }
        }

        /// <summary>고른 행의 요약 줄 — 적은 순서 그대로, 줄 수는 늘 같다(값이 없는 줄은 빈 글자). 고른 행이 없으면 모두 빈 줄이다.</summary>
        internal List<SummaryLine> SummaryOf(DataRow row)
        {
            List<SummaryLine> lines = new List<SummaryLine>();

            foreach (SummarySpec spec in this.summaries)
            {
                List<string> values = new List<string>();
                bool hold = false;
                bool scrap = false;

                foreach (Field field in spec.Fields)
                {
                    string value = row == null || field == null ? string.Empty : field.Text(row);

                    if (spec.Flow || value.Length > 0)
                    {
                        values.Add(value);
                    }

                    if (row != null && field != null)
                    {
                        hold = hold || this.chain.IsHeld(field, row);
                        scrap = scrap || this.chain.IsScrapped(field, row);
                    }
                }

                string text;

                if (!spec.Flow)
                {
                    text = string.Join(Separator, values.ToArray());
                }
                else if (values[0].Length == 0 && values[1].Length == 0)
                {
                    text = string.Empty;
                }
                else
                {
                    text = (spec.Caption.Length > 0 ? spec.Caption + " " : string.Empty)
                            + (values[1].Length == 0 ? values[0]
                                    : values[0].Length == 0 ? FlowArrow.TrimStart() + values[1]
                                    : values[0] + FlowArrow + values[1]);
                }

                lines.Add(new SummaryLine(text, hold, scrap));
            }

            return lines;
        }

        /// <summary>
        /// 표시 칸 — <paramref name="id"/> 칸(Lot Id 류)의 Hold · Scrap 판정 칸을 알린다. 두 판정 칸은 그리드에 보이지 않는다.
        /// Id 가 있고 <paramref name="scrap"/> 이 <c>Y</c> 면 그 Id 칸이 빨간 알약, <paramref name="hold"/> 가 <c>Y</c> 면 노란 알약이다(Scrap 이 먼저).
        /// 요약 줄(<see cref="Summary"/>)에는 그 Id 뒤에 <c>Hold</c> · <c>Scrap</c> 이 붙는다.
        /// </summary>
        public ReportDefinition Mark(Field id, Field hold, Field scrap)
        {
            this.chain.AddMark(id, hold, scrap);
            return this;
        }

        /// <summary>이름이 <c>_TM</c> · <c>_DT</c> 로 끝나지 않는 일시 칸 — 일시 형식과 인디케이터 단계에 넣는다.</summary>
        public ReportDefinition Times(params Field[] fields)
        {
            this.chain.AddTimes(fields);
            return this;
        }

        /// <summary>
        /// 분할 레일의 줄 하나 — 바깥 묶음부터 적는다(예: Wafer 다음 Chip). <paramref name="keys"/> 의 값이 모두 같은 이웃 행은 같은 묶음이라
        /// 세로선으로 이어지고, 묶음의 첫 행에 점이 선다. 안쪽 줄은 바깥 줄도 같을 때만 이어진다. 키가 하나라도 빈 행은 어느 행과도 이어지지 않는다.
        /// 점은 <paramref name="dot"/> 칸에 값이 있으면 채운 점, 없으면 빈 점이다. 이웃은 화면에 보이는 순서로 본다 — 칸 필터 · 정렬 뒤에도 맞는다.
        /// 레일 칸은 조회 전에도 보이고, 엑셀 · 복사 · 칸 필터 · 찾기에는 나가지 않는다. **줄도 행 점도 적지 않으면 레일 칸이 없다.**
        /// </summary>
        public ReportDefinition RailLane(Field dot, params Field[] keys)
        {
            this.chain.AddRailLane(dot, keys);
            return this;
        }

        /// <summary>
        /// 바로 앞에 적은 줄을 끊는 칸 — 이 칸의 값이 달라지는 자리에서 그 줄이 끊기고 새 점이 선다(예: Remake Type 이 바뀌면 다시 만든 Chip).
        /// 키와 달리 빈 값끼리는 같은 값이다. 이 선언을 지우면 그 칸으로는 끊지 않는다.
        /// </summary>
        public ReportDefinition RailSplit(params Field[] fields)
        {
            this.chain.AddRailSplit(fields);
            return this;
        }

        /// <summary>분할 레일의 행 점(맨 오른쪽 줄) — 행마다 하나 서고, <paramref name="dot"/> 칸에 값이 있으면 채운 점, 없으면 빈 점이다.</summary>
        public ReportDefinition RailLeaf(Field dot)
        {
            this.chain.SetRailLeaf(dot);
            return this;
        }

        /// <summary>
        /// 병합 키 — 이 칸의 값이 같은 이웃 행을 한 묶음(예: 의뢰서)으로 보고, 그 안에서 위아래 값이 같은 칸을 모두 한 칸으로 합쳐 보인다
        /// (그리드의 <c>MergeKeyMember</c> + 모든 칸 <c>MergeCells</c>). 묶음을 넘어서는 값이 같아도 합치지 않고, 빈 칸과 키가 빈 줄은 합치지 않는다.
        /// 합친 칸을 누르면 그 덩어리의 줄이 모두 하이라이트된다(선택은 누른 줄 하나 그대로다). **적지 않으면 아무 칸도 합치지 않는다.**
        /// </summary>
        public ReportDefinition MergeKey(Field field)
        {
            this.mergeKeyMember = field == null ? string.Empty : field.Name;
            return this;
        }

        internal string MergeKeyMember
        {
            get { return this.mergeKeyMember; }
        }

        public ReportDefinition Hide(params string[] columns)
        {
            this.hidden.AddRange(columns ?? new string[0]);
            return this;
        }

        public ReportDefinition Columns(Func<GridColumns, GridColumns> columnDecorator)
        {
            this.decorate = columnDecorator;
            return this;
        }

        internal static void Each(GridColumns columns, IEnumerable<string> names, Action<ModernDataGridColumn> apply)
        {
            List<string> wanted = new List<string>(names);

            foreach (ModernDataGridColumn column in columns.ToArray())
            {
                foreach (string name in wanted)
                {
                    if (string.Equals(column.DataPropertyName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        apply(column);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 상태바의 행 수 뒤에 붙는 집계 글자 — Key 첫 칸의 고유 수와 실패 행 수(판정을 적었을 때). 예: <c> · Requests 8 · FAIL 2</c>.
        /// 판정 칸이 응답에 없으면 실패 수는 <c>-</c> 다. 받은 표가 없으면 빈 글자.
        /// </summary>
        internal string CountSummary(DataTable table, IList<DataRow> rows)
        {
            if (table == null)
            {
                return string.Empty;
            }

            List<string> parts = new List<string>();

            if (this.keyFields.Length > 0 && table.Columns.Contains(this.keyFields[0].Name))
            {
                parts.Add(PluralOf(this.keyFields[0]) + " "
                        + DistinctCount(rows, this.keyFields[0].Name).ToString("N0", CultureInfo.InvariantCulture));
            }

            if (this.chain.HasJudges && this.CountFailedRows)
            {
                parts.Add(this.chain.FailValue + " " + (this.chain.JudgesIn(table)
                        ? this.chain.FailedCount(rows).ToString("N0", CultureInfo.InvariantCulture)
                        : NoValueText));
            }

            return parts.Count == 0 ? string.Empty : Separator + string.Join(Separator, parts.ToArray());
        }

        internal List<ReportChain.IndicatorBand> IndicatorBands()
        {
            return this.chain.IndicatorBands(this.BandFields());
        }

        internal GridColumns BuildColumns(DataTable table)
        {
            List<ColumnBand> bands = this.Bands(table);
            string[] order = Order(bands);
            GridColumns columns = GridColumns.Of(table ?? EmptyTable(order)).Only(order);

            // 리포트의 글자와 머리글은 가운데 정렬이다 — 이름 관례 · 캡션 사전의 왼쪽 정렬만 가운데로 돌리고(머리글의 위 · 아래
            // 작은 글씨 줄도 같다), 이름 관례의 오른쪽 정렬(수량)과 엔티티가 적은 정렬은 그대로 둔다(엔티티 선언은 바로 아래에서 덮어쓴다).
            foreach (ModernDataGridColumn column in columns.ToArray())
            {
                if (column.TextAlignment == GridTextAlignment.Left)
                {
                    column.TextAlignment = GridTextAlignment.Center;
                }

                if (column.HeaderAlignment == GridTextAlignment.Left)
                {
                    column.HeaderAlignment = GridTextAlignment.Center;
                }

                if (column.TopLabelAlignment == GridTextAlignment.Left)
                {
                    column.TopLabelAlignment = GridTextAlignment.Center;
                }

                if (column.BottomLabelAlignment == GridTextAlignment.Left)
                {
                    column.BottomLabelAlignment = GridTextAlignment.Center;
                }
            }

            foreach (EntityDefinition entity in this.bandEntities)
            {
                ApplyFieldSettings(columns, entity);
            }

            this.chain.Decorate(columns, this.BandFields());

            foreach (Field field in this.keyFields)
            {
                columns.Column(field.Name).TopLabel(string.Empty);
            }

            if (this.decorate != null)
            {
                columns = this.decorate(columns);
            }

            foreach (ColumnBand band in bands)
            {
                ColumnBand current = band;
                Each(columns, current.Columns, column => column.HeaderGroup = current.Caption);
            }

            // 병합 키를 적었으면 모든 칸을 합칠 수 있게 둔다 — 그리드가 키가 같은 행 안에서 값이 같은 칸만 합친다.
            // 분할 레일은 값이 없는 그림 칸이라 합치지 않는다(합친 덮개가 줄과 점을 가린다).
            if (this.mergeKeyMember.Length > 0)
            {
                foreach (ModernDataGridColumn column in columns.ToArray())
                {
                    column.MergeCells = column.Kind != GridColumnKind.Rail;
                }
            }

            return columns;
        }

        internal List<ReportCondition> PrimaryConditions()
        {
            return this.ConditionsWhere(true);
        }

        internal List<ReportCondition> DrawerConditions()
        {
            return this.ConditionsWhere(false);
        }

        internal bool RequiredComplete()
        {
            foreach (ReportCondition condition in this.conditions)
            {
                if (condition.IsRequired && !condition.IsComplete)
                {
                    return false;
                }
            }

            return true;
        }

        internal RequestParameters Parameters()
        {
            return this.ParametersOf(false);
        }

        /// <summary>후보 콤보의 후보를 정하는 바탕 조건(후보 콤보 자신을 뺀 조건)의 값 묶음.</summary>
        internal RequestParameters BasisParameters()
        {
            return this.ParametersOf(true);
        }

        /// <summary>바탕 조건의 값을 이은 글자 — 같으면 후보를 다시 받지 않는다.</summary>
        internal string BasisKey()
        {
            List<object> pairs = new List<object>();

            foreach (ReportCondition condition in this.conditions)
            {
                if (condition.IsBasis)
                {
                    condition.AppendValues(pairs);
                }
            }

            List<string> parts = new List<string>();

            for (int index = 1; index < pairs.Count; index = index + 2)
            {
                parts.Add(Convert.ToString(pairs[index], CultureInfo.InvariantCulture) ?? string.Empty);
            }

            return string.Join("|", parts.ToArray());
        }

        internal void Prepare(DataTable rows)
        {
            if (rows == null)
            {
                return;
            }

            this.chain.EnsureColumns(rows);
            this.chain.FillRows(rows, this.ShownCells(rows));
        }

        /// <summary>
        /// 그리드에 실제로 놓이는 띠의 칸 — 칸 손질(<see cref="Columns"/>)까지 끝난 순서 그대로, 칸 이름과 그 칸의 묶음 이름.
        /// 묶음 이름이 없는 칸은 띠가 아니라 뺀다. Key 칸도 제 묶음의 칸이다 — 번호만 있는 줄은 그 묶음의 단계로 센다.
        /// "지금 단계"는 이 순서의 가장 오른쪽 값으로 정한다.
        /// </summary>
        private List<KeyValuePair<string, string>> ShownCells(DataTable rows)
        {
            List<KeyValuePair<string, string>> cells = new List<KeyValuePair<string, string>>();

            foreach (ModernDataGridColumn column in this.BuildColumns(rows).ToArray())
            {
                if (string.IsNullOrEmpty(column.HeaderGroup))
                {
                    continue;
                }

                cells.Add(new KeyValuePair<string, string>(column.DataPropertyName, column.HeaderGroup));
            }

            return cells;
        }

        internal string KeyText(DataRow row)
        {
            if (row == null)
            {
                return NoValueText;
            }

            List<string> parts = new List<string>();

            foreach (Field field in this.keyFields)
            {
                string value = field.Text(row);

                if (value.Length > 0)
                {
                    parts.Add(value);
                }
            }

            return parts.Count == 0 ? NoValueText : string.Join(Separator, parts.ToArray());
        }

        /// <summary>리포트 엔티티의 칸을 선언 순서대로 — 묶음 표시가 없는 칸까지 포함한다.</summary>
        private List<Field> BandFields()
        {
            List<Field> fields = new List<Field>();

            foreach (EntityDefinition entity in this.bandEntities)
            {
                foreach (Field field in entity.AllFields)
                {
                    if (!fields.Contains(field))
                    {
                        fields.Add(field);
                    }
                }
            }

            return fields;
        }

        /// <summary>
        /// 묶음 순서 — 엔티티 묶음이 표시가 처음 나온 순서대로 선다. Key 칸도 선언한 자리의 묶음에 선다(묶음 표시가 없는 Key 칸만 맨 앞).
        /// 기본으로 고정하는 칸은 없다 — 그리드는 묶음이 고정 경계에 걸칠 수 없고, 사용자가 우클릭으로 고정하면 그 묶음 끝까지 고정된다.
        /// 선언하지 않은 응답 칸은 어디에도 없다.
        /// </summary>
        private List<ColumnBand> Bands(DataTable table)
        {
            List<ColumnBand> bands = new List<ColumnBand>();
            HashSet<string> hiddenNames = new HashSet<string>(this.hidden, StringComparer.OrdinalIgnoreCase);
            HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> leading = new List<string>();

            // 맨 앞 — 분할 레일(적었을 때)과 묶음 표시가 없는 Key 칸(있을 때). 머리 묶음 이름이 없고 고정하지 않는다.
            // 묶음 표시가 있는 Key 칸은 엔티티 선언 순서대로 제 묶음 안에 선다(2026-11-21).
            if (this.chain.HasRail)
            {
                leading.Add(ReportChain.RailColumn);
            }

            foreach (Field field in this.keyFields)
            {
                if (field.BandSetting == null)
                {
                    leading.Add(field.Name);
                }
            }

            AddBand(bands, taken, string.Empty, leading);

            List<string> bandOrder = new List<string>();
            Dictionary<string, List<string>> bandColumns = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (Field field in this.BandFields())
            {
                if (field.BandSetting == null || hiddenNames.Contains(field.Name))
                {
                    continue;
                }

                string shown = this.chain.ShownColumn(field, table);

                if (shown == null || !taken.Add(shown))
                {
                    continue;
                }

                List<string> names;

                if (!bandColumns.TryGetValue(field.BandSetting, out names))
                {
                    names = new List<string>();
                    bandColumns.Add(field.BandSetting, names);
                    bandOrder.Add(field.BandSetting);
                }

                names.Add(shown);
            }

            foreach (string caption in bandOrder)
            {
                AddBand(bands, taken, caption, bandColumns[caption]);
            }

            return bands;
        }

        private RequestParameters ParametersOf(bool basisOnly)
        {
            List<object> pairs = new List<object>();

            foreach (ReportCondition condition in this.conditions)
            {
                if (!basisOnly || condition.IsBasis)
                {
                    condition.AppendValues(pairs);
                }
            }

            return RequestParameters.Of(pairs.ToArray());
        }

        private List<ReportCondition> ConditionsWhere(bool primary)
        {
            List<ReportCondition> found = new List<ReportCondition>();

            foreach (ReportCondition condition in this.conditions)
            {
                if (condition.IsPrimary == primary)
                {
                    found.Add(condition);
                }
            }

            return found;
        }

        private static void AddBand(List<ColumnBand> bands, HashSet<string> taken, string caption, List<string> columns)
        {
            if (columns.Count == 0)
            {
                return;
            }

            bands.Add(new ColumnBand(caption, columns.ToArray()));
            taken.UnionWith(columns);
        }

        private static string[] Order(List<ColumnBand> bands)
        {
            List<string> order = new List<string>();

            foreach (ColumnBand band in bands)
            {
                foreach (string column in band.Columns)
                {
                    if (!order.Contains(column))
                    {
                        order.Add(column);
                    }
                }
            }

            return order.ToArray();
        }

        /// <summary>엔티티 칸 선언(캡션 · 위아래 글씨 · 형식 · 정렬 · 배지)을 그리드 칸에 옮긴다 — <c>EntityDefinition.Columns</c> 와 같은 규칙.</summary>
        private static void ApplyFieldSettings(GridColumns columns, EntityDefinition entity)
        {
            foreach (Field field in entity.AllFields)
            {
                if (field.CaptionSetting != null)
                {
                    columns.Column(field.Name).Caption(field.CaptionSetting);
                }

                if (field.TopLabelSetting != null)
                {
                    columns.Column(field.Name).TopLabel(field.TopLabelSetting);
                }

                if (field.BottomLabelSetting != null)
                {
                    columns.Column(field.Name).BottomLabel(field.BottomLabelSetting);
                }

                if (field.FormatSetting != null)
                {
                    columns.Column(field.Name).Format(field.FormatSetting);
                }

                if (field.TextAlignmentSetting.HasValue)
                {
                    columns.Column(field.Name).TextAlignment(field.TextAlignmentSetting.Value);
                }

                if (field.HeaderAlignmentSetting.HasValue)
                {
                    columns.Column(field.Name).HeaderAlignment(field.HeaderAlignmentSetting.Value);
                }

                if (field.TopLabelAlignmentSetting.HasValue)
                {
                    columns.Column(field.Name).TopLabelAlignment(field.TopLabelAlignmentSetting.Value);
                }

                if (field.BottomLabelAlignmentSetting.HasValue)
                {
                    columns.Column(field.Name).BottomLabelAlignment(field.BottomLabelAlignmentSetting.Value);
                }

                if (field.BadgeSetting)
                {
                    columns.Column(field.Name).Badge();
                }
            }
        }

        /// <summary>Key 첫 칸의 집계 이름 — 그 칸의 묶음 이름 복수형("Request" → "Requests"). 묶음 표시가 없으면 "Rows".</summary>
        private static string PluralOf(Field field)
        {
            if (field.BandSetting == null)
            {
                return KeyCountFallback;
            }

            string name = field.BandSetting;
            return name.EndsWith("s", StringComparison.OrdinalIgnoreCase) ? name + "es" : name + "s";
        }

        private static int DistinctCount(IList<DataRow> rows, string column)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow row in rows)
            {
                string id = TableHelper.CellText(row, column).Trim();

                if (id.Length > 0)
                {
                    ids.Add(id);
                }
            }

            return ids.Count;
        }

        private static DataTable EmptyTable(IList<string> columns)
        {
            DataTable table = new DataTable("REPORT");

            foreach (string column in columns)
            {
                if (!table.Columns.Contains(column))
                {
                    table.Columns.Add(column, typeof(string));
                }
            }

            return table;
        }

        /// <summary>고른 행의 요약 한 줄 — 글자와 표시(Hold · Scrap).</summary>
        internal sealed class SummaryLine
        {
            private readonly string text;
            private readonly bool hold;
            private readonly bool scrap;

            internal SummaryLine(string text, bool hold, bool scrap)
            {
                this.text = text ?? string.Empty;
                this.hold = hold;
                this.scrap = scrap;
            }

            internal string Text
            {
                get { return this.text; }
            }

            internal bool Hold
            {
                get { return this.hold; }
            }

            internal bool Scrap
            {
                get { return this.scrap; }
            }
        }

        private sealed class SummarySpec
        {
            private readonly string caption;
            private readonly Field[] fields;
            private readonly bool flow;

            internal SummarySpec(string caption, Field[] fields, bool flow)
            {
                this.caption = caption;
                this.fields = fields;
                this.flow = flow;
            }

            internal string Caption
            {
                get { return this.caption; }
            }

            internal Field[] Fields
            {
                get { return this.fields; }
            }

            internal bool Flow
            {
                get { return this.flow; }
            }
        }

        internal sealed class ColumnBand
        {
            private readonly string caption;
            private readonly string[] columns;

            internal ColumnBand(string caption, string[] columns)
            {
                this.caption = caption ?? string.Empty;
                this.columns = columns ?? new string[0];
            }

            internal string Caption
            {
                get { return this.caption; }
            }

            internal string[] Columns
            {
                get { return this.columns; }
            }
        }
    }
}
