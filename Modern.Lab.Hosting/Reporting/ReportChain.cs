using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Data;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Reporting
{
    /// <summary>
    /// 진행 행 — 그리드 한 줄이 왼쪽에서 오른쪽으로 읽히는 한 길이 되게 하는 규칙 묶음(2026-11-20).
    /// 공통 컨트롤(그리드 · 단계 표시)에 있는 기능만 쓴다(2026-11-22). 없는 칸은 비어 있다 — 화면이 단계를 추리지 않는다.
    /// 작업 세 일시(준비 · 시작 · 종료)는 화면에서 **칸 하나**다 — 종료 → 시작 → 준비 순으로 값이 있는 상태와 그 일시(<c>Job Start 2026-11-22 08:30</c>).
    /// 그리드의 일시는 연도까지 보이고(2026-11-23), 인디케이터는 단계 칸이 좁아 월-일까지만 보인다(<c>Job Start 11-22 08:30</c>).
    /// 그리드의 배지 칸으로 그린다 — 시작은 강조색 알약 + 도는 테두리, 준비는 옅은 파란 알약, 종료는 알약 없는 글자다.
    /// 글자로 보일 줄에는 바탕이 투명한 배지 색(화면 바탕색 + 투명)을 준다 — 배지가 글자색을 그 바탕에서 유도하므로 어느 테마에서도 읽힌다.
    /// 정렬 · 필터 · 찾기 · 엑셀은 그 칸의 글자 그대로다 — 세 일시 칸은 화면에도 엑셀에도 나가지 않는다.
    /// 판정 칸은 실패 값이면 빨간 알약이고 그 밖의 값은 글자다. 표시 칸(Lot Id 류)의 Hold · Scrap 판정 칸은 그리드에 보이지 않고,
    /// 그 Id 칸이 Hold 면 노란 알약, Scrap 이면 빨간 알약이다(줄 바탕은 칠하지 않는다 — 세로로 합친 칸이 줄 바탕을 덮는다).
    /// 줄마다 값이 있는 가장 오른쪽 칸의 묶음(<c>Band</c>)이 그 줄의 "지금 단계"이고, 단계별 행 수를 세는 데만 쓴다.
    /// 오른쪽은 그리드에 실제로 놓인 칸 순서로 본다.
    /// 인디케이터는 일시 칸 하나 · 작업 하나가 단계 하나이고, 모든 묶음의 단계가 첫 단계부터 마지막 단계까지 한 줄로 이어진다.
    /// 분할 레일(2026-11-24)은 그리드 맨 왼쪽의 좁은 그림 칸이다 — 줄(lane)마다 이웃 행이 같은 묶음이면 세로선으로 잇고 묶음의 첫 행에 점을 찍는다.
    /// 틀은 줄마다 묶음 키 칸 하나를 채우고(키 칸의 값을 이은 것), 그리드의 레일 칸이 화면에 보이는 순서로 이웃 행의 그 값을 견준다.
    /// </summary>
    internal sealed class ReportChain
    {
        internal const string StepLabelColumn = "LABEL";
        internal const string StepStateColumn = "STATE";

        private const string StepCompleted = "Completed";
        private const string StepCurrent = "Current";
        private const string StepPending = "Pending";
        private const string StepFailed = "Failed";
        private const int ElapsedParts = 3;
        private const string ColorSuffix = "_COLOR";
        private const string SpinSuffix = "_SPIN";
        private const string JobSuffix = "_JOB";
        internal const string BandColumn = "CHAIN_BAND";
        private const string TimeFormat = "yyyy-MM-dd HH:mm";
        private const string StepTimeFormat = "MM-dd HH:mm";
        private const string YesValue = "Y";
        private const string JobCaptionPrefix = "Job ";
        internal const string RailColumn = "SPLIT_RAIL";
        private const string RailKeyPrefix = "SPLIT_RAIL_KEY_";
        private const string RailKeySeparator = "\u001F";

        private static readonly string[] TimeSuffixes = { "_TM", "_DT" };
        private static readonly string[] PhaseNames = { "Prep", "Start", "End" };

        private readonly List<Job> jobs = new List<Job>();
        private readonly List<Field> judges = new List<Field>();
        private readonly List<Mark> marks = new List<Mark>();
        private readonly List<RailLane> railLanes = new List<RailLane>();
        private readonly List<Field> extraTimes = new List<Field>();
        private readonly List<ShownCell> shownCells = new List<ShownCell>();
        private Field railLeaf;
        private string railCaption = string.Empty;
        private string failValue = string.Empty;

        internal bool HasJudges
        {
            get { return this.judges.Count > 0 && this.failValue.Length > 0; }
        }

        internal string FailValue
        {
            get { return this.failValue; }
        }

        internal string RailCaption
        {
            get { return this.railCaption; }
            set { this.railCaption = value ?? string.Empty; }
        }

        /// <summary>분할 레일을 적었는지 — 줄이나 행 점 중 하나라도 적었으면 그리드 맨 앞에 레일 칸이 선다.</summary>
        internal bool HasRail
        {
            get { return this.railLanes.Count > 0 || this.railLeaf != null; }
        }

        /// <summary>응답 표에 판정 칸이 하나라도 있는지 — 없으면 실패 행 수를 셀 수 없다.</summary>
        internal bool JudgesIn(DataTable table)
        {
            foreach (Field judge in this.judges)
            {
                if (table != null && table.Columns.Contains(judge.Name))
                {
                    return true;
                }
            }

            return false;
        }

        internal void AddJob(string name, Field prep, Field start, Field end)
        {
            this.jobs.Add(new Job(name, prep, start, end));
        }

        internal void SetJudges(string value, Field[] fields)
        {
            this.failValue = value ?? string.Empty;
            this.judges.Clear();
            this.judges.AddRange(fields ?? new Field[0]);
        }

        internal void AddMark(Field id, Field hold, Field scrap)
        {
            this.marks.Add(new Mark(id, hold, scrap));
        }

        internal void AddRailLane(Field dot, Field[] keys)
        {
            this.railLanes.Add(new RailLane(dot, keys ?? new Field[0], RailKeyPrefix + this.railLanes.Count.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>바로 앞에 적은 줄을 끊는 칸을 더한다. 줄을 아직 적지 않았으면 아무 일도 하지 않는다.</summary>
        internal void AddRailSplit(Field[] fields)
        {
            if (this.railLanes.Count > 0)
            {
                this.railLanes[this.railLanes.Count - 1].AddSplits(fields ?? new Field[0]);
            }
        }

        internal void SetRailLeaf(Field dot)
        {
            this.railLeaf = dot;
        }

        internal void AddTimes(Field[] fields)
        {
            this.extraTimes.AddRange(fields ?? new Field[0]);
        }

        /// <summary>
        /// 응답 표에 틀의 보조 칸(작업 칸과 그 배지 색 · 도는 테두리, 판정 · 표시 칸의 배지 색, 지금 단계, 분할 레일과 그 묶음 키)을 만든다. 값은 <see cref="FillRows"/> 가 채운다.
        /// 그리드 칸을 만들기 전에 불러야 한다 — 작업 칸이 표에 있어야 그리드 칸이 된다.
        /// </summary>
        internal void EnsureColumns(DataTable rows)
        {
            if (rows == null)
            {
                return;
            }

            TableHelper.EnsureColumn(rows, BandColumn, typeof(string));

            // 작업 칸 — 세 일시 칸 중 하나라도 응답에 있을 때만 만든다(하나도 없으면 그 작업은 화면에 없다).
            foreach (Job job in this.jobs)
            {
                if (!job.ExistsIn(rows))
                {
                    continue;
                }

                TableHelper.EnsureColumn(rows, job.CellColumn, typeof(string));
                TableHelper.EnsureColumn(rows, job.ColorColumn, typeof(string));
                TableHelper.EnsureColumn(rows, job.SpinColumn, typeof(string));
            }

            foreach (Field judge in this.judges)
            {
                TableHelper.EnsureColumn(rows, judge.Name + ColorSuffix, typeof(string));
            }

            foreach (Mark mark in this.marks)
            {
                TableHelper.EnsureColumn(rows, mark.ColorColumn, typeof(string));
            }

            // 분할 레일 — 그림 칸 하나(값은 비어 있다)와 줄마다의 묶음 키 칸. 키 칸은 그리드 칸이 되지 않는다(레일이 읽기만 한다).
            if (this.HasRail)
            {
                TableHelper.EnsureColumn(rows, RailColumn, typeof(string));

                foreach (RailLane lane in this.railLanes)
                {
                    TableHelper.EnsureColumn(rows, lane.KeyColumn, typeof(string));
                }
            }
        }

        /// <summary>
        /// 보조 칸의 값을 채운다. <paramref name="shown"/> 은 그리드에 실제로 놓이는 띠의 칸을 왼쪽부터 적은 것(칸 이름 → 묶음 이름)이다 —
        /// 리포트의 칸 손질(<c>Columns</c>)까지 끝난 순서라 "값이 있는 가장 오른쪽 칸의 묶음"이 화면과 같다.
        /// </summary>
        internal void FillRows(DataTable rows, IList<KeyValuePair<string, string>> shown)
        {
            if (rows == null)
            {
                return;
            }

            this.shownCells.Clear();

            foreach (KeyValuePair<string, string> cell in shown)
            {
                this.shownCells.Add(new ShownCell(cell.Key, cell.Value));
            }

            // 배지 색은 지금 테마의 토큰에서 읽는다 — 테마를 바꾸면 다음 조회부터 새 색이다.
            // 글자로 보일 줄의 색은 화면 바탕색에 투명을 준 것이다(#00RRGGBB) — 바탕은 안 보이고 글자색만 그 바탕에 맞게 유도된다.
            BadgeColors colors = new BadgeColors(
                    HexOf(ModernTheme.Accent),
                    HexOf(ModernTokenColors.Get("Brush.InfoBackground", System.Drawing.Color.FromArgb(0xDB, 0xEA, 0xFE))),
                    HexOf(ModernTokenColors.Get("Brush.ErrorBackground", System.Drawing.Color.FromArgb(0xFE, 0xE2, 0xE2))),
                    HexOf(ModernTokenColors.Get("Brush.WarningBackground", System.Drawing.Color.FromArgb(0xFE, 0xF3, 0xC7))),
                    "#00" + HexOf(ModernTheme.Surface).Substring(1));

            foreach (DataRow row in rows.Rows)
            {
                this.Fill(row, colors);
            }
        }

        /// <summary>
        /// 엔티티 칸 하나가 그리드에서 보이는 칸 이름 — 응답에 있으면 그 칸 그대로다. 작업의 준비 칸은 그 자리에 작업 칸 하나가 서고
        /// (세 일시 중 하나라도 응답에 있을 때) 시작 · 종료 칸은 화면에 없다. 표시의 Hold · Scrap 판정 칸도 없다.
        /// </summary>
        internal string ShownColumn(Field field, DataTable table)
        {
            Job job = this.JobOf(field);

            if (job != null)
            {
                return job.Phases[Job.PrepPhase] == field && (table == null || job.ExistsIn(table)) ? job.CellColumn : null;
            }

            foreach (Mark mark in this.marks)
            {
                if (mark.Hold == field || mark.Scrap == field)
                {
                    return null;
                }
            }

            return Exists(table, field.Name) ? field.Name : null;
        }

        /// <summary>
        /// 화면 칸 꾸밈 — 그리드에 있는 배지 칸으로 그린다. 작업은 칸 하나(머리 = 작업 이름)이고 시작은 강조색 알약 + 도는 테두리,
        /// 준비는 옅은 파란 알약, 종료는 글자다. 판정은 실패만 빨간 알약이고, 표시 칸(Lot Id 류)은 Hold 면 노란 알약 · Scrap 이면 빨간 알약이다.
        /// 배지 폭은 값마다 제 폭이다 — 글자로 보이는 줄과 왼쪽이 맞는다.
        /// </summary>
        internal void Decorate(GridColumns columns, IList<Field> fields)
        {
            foreach (Field field in fields)
            {
                if (field.BandSetting == null)
                {
                    continue;
                }

                Job job = this.JobOf(field);

                if (job != null)
                {
                    // 작업 칸 하나 — 준비 칸의 자리에 선다. 머리는 작업 이름이다.
                    if (job.Phases[Job.PrepPhase] == field)
                    {
                        columns.Column(job.CellColumn).Caption(job.Name).Badge().BadgeColor(job.ColorColumn).BadgeSpin(job.SpinColumn)
                                .BadgeWidthByValue();
                        ReportDefinition.Each(columns, new[] { job.CellColumn }, column => column.BadgeShape = ChipShape.Pill);
                    }

                    continue;
                }

                if (this.judges.Contains(field))
                {
                    columns.Column(field.Name).Badge().BadgeColor(field.Name + ColorSuffix).BadgeWidthByValue();
                    ReportDefinition.Each(columns, new[] { field.Name }, column => column.BadgeShape = ChipShape.Pill);
                    continue;
                }

                Mark mark = this.MarkOfId(field);

                if (mark != null)
                {
                    columns.Column(field.Name).Badge().BadgeColor(mark.ColorColumn).BadgeWidthByValue();
                    ReportDefinition.Each(columns, new[] { field.Name }, column => column.BadgeShape = ChipShape.Pill);
                    continue;
                }

                if (this.IsTime(field) && field.FormatSetting == null)
                {
                    columns.Column(field.Name).Format(TimeFormat);
                }
            }

            // 분할 레일 — 그리드의 레일 칸(GridColumnKind.Rail)으로 그린다. 값이 없는 그림 칸이라 칸 필터를 끄고, 위 작은 글씨도 없다.
            if (this.HasRail)
            {
                string keyMembers = string.Join(",", this.RailKeyColumns());
                string dotMembers = string.Join(",", this.RailDotColumns());

                ReportDefinition.Each(columns, new[] { RailColumn }, column =>
                {
                    column.Kind = GridColumnKind.Rail;
                    column.HeaderText = this.railCaption;
                    column.TopLabel = string.Empty;
                    column.AllowFilter = false;
                    column.RailKeyMembers = keyMembers;
                    column.RailDotMembers = dotMembers;
                });
            }
        }

        /// <summary>그 줄의 지금 단계 — 값이 있는 가장 오른쪽 칸의 묶음 이름. 값이 하나도 없으면 빈 글자.</summary>
        internal static string BandOf(DataRow row)
        {
            return CellOf(row, BandColumn);
        }

        /// <summary>
        /// 인디케이터의 묶음 목록 — 묶음마다 일시 칸 하나 · 작업 하나가 선언 순서대로 단계가 된다(작업은 준비 칸의 자리에 단계 하나).
        /// 작업 단계에는 그 작업 뒤에 선언된 판정 칸이 붙는다. 단계가 없는 묶음은 빠진다.
        /// </summary>
        internal List<IndicatorBand> IndicatorBands(IList<Field> fields)
        {
            List<IndicatorBand> bands = new List<IndicatorBand>();
            Dictionary<Job, Field> jobJudges = new Dictionary<Job, Field>();

            foreach (KeyValuePair<Field, Job> pair in this.JudgeJobs(fields))
            {
                jobJudges[pair.Value] = pair.Key;
            }

            foreach (Field field in fields)
            {
                if (field.BandSetting == null || !this.IsTime(field))
                {
                    continue;
                }

                Job job = this.JobOf(field);

                if (job != null && job.Phases[Job.PrepPhase] != field)
                {
                    continue;
                }

                IndicatorBand band = null;

                foreach (IndicatorBand existing in bands)
                {
                    if (string.Equals(existing.Caption, field.BandSetting, StringComparison.Ordinal))
                    {
                        band = existing;
                        break;
                    }
                }

                if (band == null)
                {
                    band = new IndicatorBand(field.BandSetting);
                    bands.Add(band);
                }

                Field judge = null;

                if (job != null)
                {
                    jobJudges.TryGetValue(job, out judge);
                }

                band.Steps.Add(new IndicatorStep(field, job, judge));
            }

            return bands;
        }

        /// <summary>
        /// 고른 행의 단계 전부 — 묶음 순서대로 이어 한 줄이다. 일시 단계는 일시가 있으면 완료(이름 아래에 일시), 없으면 대기다.
        /// 작업 단계는 이름 아래에 가장 뒤 상태와 그 일시(<c>Job Start 11-22 08:30</c>)가 붙고 — 준비 · 시작이면 현재, 종료면 완료,
        /// 값이 없으면 대기다. 그 작업의 판정이 실패 값이면 실패가 먼저다.
        /// </summary>
        internal DataTable Indicator(IList<IndicatorBand> bands, DataRow row)
        {
            DataTable steps = new DataTable();
            steps.Columns.Add(StepLabelColumn, typeof(string));
            steps.Columns.Add(StepStateColumn, typeof(string));

            foreach (IndicatorBand band in bands)
            {
                foreach (IndicatorStep step in band.Steps)
                {
                    if (step.Job == null)
                    {
                        string value = CellOf(row, step.Field.Name);
                        string caption = CaptionOf(step.Field).HeaderText;
                        steps.Rows.Add(
                                value.Length > 0 ? caption + "\n" + TimeTextOf(row, step.Field.Name, StepTimeFormat) : caption,
                                value.Length > 0 ? StepCompleted : StepPending);
                        continue;
                    }

                    int phase = step.Job.LatestPhase(row);

                    if (phase < 0)
                    {
                        steps.Rows.Add(step.Job.Name, StepPending);
                        continue;
                    }

                    string state = step.Judge != null && this.IsFail(row, step.Judge) ? StepFailed
                            : phase == Job.EndPhase ? StepCompleted
                            : StepCurrent;
                    steps.Rows.Add(step.Job.Name + "\n" + step.Job.CellText(row, phase, StepTimeFormat), state);
                }
            }

            return steps;
        }

        /// <summary>
        /// 고른 행의 경과 시간 — 첫 단계의 일시에서 그 행의 가장 늦은 단계 일시까지(<c>4d 18h 30m</c>). 첫 단계의 일시가 없거나
        /// 그보다 늦은 일시가 없으면 빈 글자다. 지금 시각과 견주지 않는다 — 응답에 있는 일시만 쓴다.
        /// </summary>
        internal string Elapsed(IList<IndicatorBand> bands, DataRow row)
        {
            DateTime? first = null;
            DateTime? latest = null;
            bool started = false;

            foreach (IndicatorBand band in bands)
            {
                foreach (IndicatorStep step in band.Steps)
                {
                    DateTime? time = StepTime(step, row);

                    if (!started)
                    {
                        started = true;
                        first = time;
                    }

                    if (time.HasValue && (!latest.HasValue || time.Value > latest.Value))
                    {
                        latest = time;
                    }
                }
            }

            return first.HasValue && latest.HasValue && latest.Value > first.Value
                    ? SpanText(latest.Value - first.Value, ElapsedParts)
                    : string.Empty;
        }

        /// <summary>경과 시간의 설명 글자 — 첫 단계의 이름을 붙인다(<c>Elapsed since Request Date</c>). 단계가 없으면 빈 글자.</summary>
        internal static string ElapsedCaption(IList<IndicatorBand> bands)
        {
            foreach (IndicatorBand band in bands)
            {
                foreach (IndicatorStep step in band.Steps)
                {
                    return "Elapsed since " + (step.Job == null ? CaptionOf(step.Field).HeaderText : step.Job.Name);
                }
            }

            return string.Empty;
        }

        /// <summary>그 Id 칸이 표시 칸이고 고른 행에서 Hold 인지 — Id 가 있고 Hold 판정 칸이 <c>Y</c> 일 때.</summary>
        internal bool IsHeld(Field id, DataRow row)
        {
            Mark mark = this.MarkOfId(id);
            return mark != null && CellOf(row, id.Name).Length > 0 && IsYes(row, mark.Hold);
        }

        /// <summary>그 Id 칸이 표시 칸이고 고른 행에서 Scrap 인지 — Id 가 있고 Scrap 판정 칸이 <c>Y</c> 일 때.</summary>
        internal bool IsScrapped(Field id, DataRow row)
        {
            Mark mark = this.MarkOfId(id);
            return mark != null && CellOf(row, id.Name).Length > 0 && IsYes(row, mark.Scrap);
        }

        private Mark MarkOfId(Field id)
        {
            foreach (Mark mark in this.marks)
            {
                if (mark.Id == id)
                {
                    return mark;
                }
            }

            return null;
        }

        // 단계의 일시 — 일시 단계는 그 칸의 값, 작업 단계는 가장 뒤 상태의 일시. 값이 없거나 일시로 읽히지 않으면 없음.
        private static DateTime? StepTime(IndicatorStep step, DataRow row)
        {
            if (row == null)
            {
                return null;
            }

            string column = step.Field.Name;

            if (step.Job != null)
            {
                int phase = step.Job.LatestPhase(row);

                if (phase < 0)
                {
                    return null;
                }

                column = step.Job.Phases[phase].Name;
            }

            if (!row.Table.Columns.Contains(column))
            {
                return null;
            }

            object value = row[column];

            if (value is DateTime)
            {
                return (DateTime)value;
            }

            DateTime parsed;

            return value != null && value != DBNull.Value
                    && DateTime.TryParse(
                            Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                    ? parsed
                    : (DateTime?)null;
        }

        // 걸린 시간 글자 — 일 · 시간 · 분 중 0 이 아닌 큰 단위부터 parts 개(`2d 23h` · `15h` · `40m`). 1분이 안 되면 `0m`.
        private static string SpanText(TimeSpan span, int parts)
        {
            long minutes = (long)Math.Floor(span.TotalMinutes);
            long days = minutes / 1440L;
            long hours = (minutes % 1440L) / 60L;
            long rest = minutes % 60L;
            List<string> texts = new List<string>();

            if (days > 0L)
            {
                texts.Add(days.ToString(CultureInfo.InvariantCulture) + "d");
            }

            if (hours > 0L)
            {
                texts.Add(hours.ToString(CultureInfo.InvariantCulture) + "h");
            }

            if (rest > 0L || texts.Count == 0)
            {
                texts.Add(rest.ToString(CultureInfo.InvariantCulture) + "m");
            }

            if (texts.Count > parts)
            {
                texts.RemoveRange(parts, texts.Count - parts);
            }

            return string.Join(" ", texts.ToArray());
        }

        /// <summary>판정 칸 중 하나라도 실패 값인 행의 수 — 한 행은 한 번만 센다.</summary>
        internal int FailedCount(IList<DataRow> rows)
        {
            int failed = 0;

            foreach (DataRow row in rows)
            {
                foreach (Field judge in this.judges)
                {
                    if (this.IsFail(row, judge))
                    {
                        failed++;
                        break;
                    }
                }
            }

            return failed;
        }

        private void Fill(DataRow row, BadgeColors colors)
        {
            // 작업 칸 — 종료 → 시작 → 준비 순으로 값이 있는 상태 하나와 그 일시. 시작은 강조색 알약 + 도는 테두리, 준비는 옅은 파란 알약,
            // 종료는 알약 없는 글자다(바탕이 투명한 색).
            foreach (Job job in this.jobs)
            {
                if (!row.Table.Columns.Contains(job.CellColumn))
                {
                    continue;
                }

                int phase = job.LatestPhase(row);
                row[job.CellColumn] = phase < 0 ? string.Empty : job.CellText(row, phase, TimeFormat);
                row[job.ColorColumn] = phase == Job.StartPhase ? colors.Running
                        : phase == Job.PrepPhase ? colors.Ready
                        : phase == Job.EndPhase ? colors.Plain
                        : string.Empty;
                row[job.SpinColumn] = phase == Job.StartPhase ? YesValue : string.Empty;
            }

            // 판정 — 실패 값이면 옅은 빨간 알약, 그 밖의 값은 글자다.
            foreach (Field judge in this.judges)
            {
                row[judge.Name + ColorSuffix] = this.IsFail(row, judge) ? colors.Failed
                        : CellOf(row, judge.Name).Length > 0 ? colors.Plain
                        : string.Empty;
            }

            // 표시 칸 — Id 가 있을 때만. Scrap 이면 빨간 알약, Hold 면 노란 알약, 아니면 글자다(Scrap 이 먼저).
            foreach (Mark mark in this.marks)
            {
                bool hasId = CellOf(row, mark.Id.Name).Length > 0;
                row[mark.ColorColumn] = !hasId ? string.Empty
                        : IsYes(row, mark.Scrap) ? colors.Failed
                        : IsYes(row, mark.Hold) ? colors.Held
                        : colors.Plain;
            }

            // 분할 레일의 묶음 키 — 줄마다 키 칸의 값을 이은 것. 레일 칸이 이웃 행의 이 값을 견준다.
            foreach (RailLane lane in this.railLanes)
            {
                row[lane.KeyColumn] = lane.KeyOf(row);
            }

            // 지금 단계 — 값이 있는 가장 오른쪽 칸의 묶음(작업 칸은 위에서 채운 한 칸의 값으로 본다).
            string endBand = string.Empty;

            foreach (ShownCell cell in this.shownCells)
            {
                if (CellOf(row, cell.Column).Length > 0)
                {
                    endBand = cell.Band;
                }
            }

            row[BandColumn] = endBand;
        }

        private static string HexOf(System.Drawing.Color color)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        private string[] RailKeyColumns()
        {
            List<string> names = new List<string>();

            foreach (RailLane lane in this.railLanes)
            {
                names.Add(lane.KeyColumn);
            }

            return names.ToArray();
        }

        // 점 판정 칸 — 줄 순서대로, 마지막에 행 점의 칸. 적지 않은 자리는 빈 이름이다(그 점은 채운 점이다).
        private string[] RailDotColumns()
        {
            List<string> names = new List<string>();

            foreach (RailLane lane in this.railLanes)
            {
                names.Add(lane.Dot == null ? string.Empty : lane.Dot.Name);
            }

            names.Add(this.railLeaf == null ? string.Empty : this.railLeaf.Name);
            return names.ToArray();
        }

        private Job JobOf(Field field)
        {
            foreach (Job job in this.jobs)
            {
                if (Array.IndexOf(job.Phases, field) >= 0)
                {
                    return job;
                }
            }

            return null;
        }

        private bool IsTime(Field field)
        {
            if (this.JobOf(field) != null || this.extraTimes.Contains(field))
            {
                return true;
            }

            foreach (string suffix in TimeSuffixes)
            {
                if (field.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // 판정 칸 → 그 판정이 속한 작업 — 선언 순서에서 그 판정 앞에 가장 가까이 선언된 작업이다(같은 묶음 안에서).
        private Dictionary<Field, Job> JudgeJobs(IList<Field> fields)
        {
            Dictionary<Field, Job> owners = new Dictionary<Field, Job>();
            Job current = null;
            string band = null;

            foreach (Field field in fields)
            {
                if (field.BandSetting == null)
                {
                    continue;
                }

                if (!string.Equals(field.BandSetting, band, StringComparison.Ordinal))
                {
                    band = field.BandSetting;
                    current = null;
                }

                Job job = this.JobOf(field);

                if (job != null)
                {
                    current = job;
                }
                else if (current != null && this.judges.Contains(field))
                {
                    owners[field] = current;
                }
            }

            return owners;
        }

        private bool IsFail(DataRow row, Field judge)
        {
            return this.failValue.Length > 0
                    && string.Equals(CellOf(row, judge.Name), this.failValue, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsYes(DataRow row, Field field)
        {
            return field != null && string.Equals(CellOf(row, field.Name), YesValue, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Exists(DataTable table, string column)
        {
            return table == null || table.Columns.Contains(column);
        }

        private static string CellOf(DataRow row, string column)
        {
            if (row == null || string.IsNullOrEmpty(column) || !row.Table.Columns.Contains(column))
            {
                return string.Empty;
            }

            return TableHelper.CellText(row, column).Trim();
        }

        // 그 칸의 일시 글자 — 값이 날짜 형식(DateTime)이면 그 값에 바로 서식을 입힌다(글자로 바꿨다 다시 읽으면 PC 문화권에 따라
        // `오전 8:30` · 불기 연도가 섞여 읽히지 않거나 다른 해가 된다). 글자면 일시로 읽히는 것만 서식을 입히고, 읽히지 않으면 받은 글자 그대로다.
        private static string TimeTextOf(DataRow row, string column, string format)
        {
            if (row == null || string.IsNullOrEmpty(column) || !row.Table.Columns.Contains(column))
            {
                return string.Empty;
            }

            object value = row[column];

            if (value is DateTime)
            {
                return ((DateTime)value).ToString(format, CultureInfo.InvariantCulture);
            }

            string text = CellOf(row, column);
            DateTime parsed;

            return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                    ? parsed.ToString(format, CultureInfo.InvariantCulture)
                    : text;
        }

        // 엔티티 칸의 캡션 — 캡션 사전(이름 풀이)에 엔티티 선언을 덮어쓴 것.
        private static ModernDataGridColumn CaptionOf(Field field)
        {
            ModernDataGridColumn column = new ModernDataGridColumn(field.Name);

            if (field.CaptionSetting != null)
            {
                column.HeaderText = field.CaptionSetting;
                column.TopLabel = string.Empty;
                column.BottomLabel = string.Empty;
            }

            if (field.TopLabelSetting != null)
            {
                column.TopLabel = field.TopLabelSetting;
            }

            if (field.BottomLabelSetting != null)
            {
                column.BottomLabel = field.BottomLabelSetting;
            }

            return column;
        }

        internal sealed class IndicatorBand
        {
            private readonly string caption;
            private readonly List<IndicatorStep> steps = new List<IndicatorStep>();

            internal IndicatorBand(string caption)
            {
                this.caption = caption ?? string.Empty;
            }

            internal string Caption
            {
                get { return this.caption; }
            }

            internal List<IndicatorStep> Steps
            {
                get { return this.steps; }
            }
        }

        /// <summary>인디케이터의 단계 하나 — 일시 칸 하나이거나 작업 하나(준비 칸 자리)다. 작업 단계에는 그 작업의 판정 칸이 붙을 수 있다.</summary>
        internal sealed class IndicatorStep
        {
            private readonly Field field;
            private readonly Job job;
            private readonly Field judge;

            internal IndicatorStep(Field field, Job job, Field judge)
            {
                this.field = field;
                this.job = job;
                this.judge = judge;
            }

            internal Field Field
            {
                get { return this.field; }
            }

            internal Job Job
            {
                get { return this.job; }
            }

            internal Field Judge
            {
                get { return this.judge; }
            }
        }

        internal sealed class Job
        {
            internal const int PrepPhase = 0;
            internal const int StartPhase = 1;
            internal const int EndPhase = 2;

            private readonly string name;
            private readonly Field[] phases;
            private readonly string cellColumn;

            internal Job(string name, Field prep, Field start, Field end)
            {
                this.name = name ?? string.Empty;
                this.phases = new[] { prep, start, end };
                this.cellColumn = prep.Name + JobSuffix;
            }

            /// <summary>작업 이름 — 작업 칸의 머리글이고 인디케이터 단계 이름이다.</summary>
            internal string Name
            {
                get { return this.name; }
            }

            internal Field[] Phases
            {
                get { return this.phases; }
            }

            /// <summary>화면의 작업 칸 — 가장 뒤 상태와 그 일시 글자가 든다.</summary>
            internal string CellColumn
            {
                get { return this.cellColumn; }
            }

            /// <summary>작업 칸의 배지 색 보조 칸.</summary>
            internal string ColorColumn
            {
                get { return this.cellColumn + ColorSuffix; }
            }

            /// <summary>작업 칸의 도는 테두리 보조 칸.</summary>
            internal string SpinColumn
            {
                get { return this.cellColumn + SpinSuffix; }
            }

            /// <summary>세 일시 칸 중 하나라도 그 표에 있는지.</summary>
            internal bool ExistsIn(DataTable table)
            {
                foreach (Field phase in this.phases)
                {
                    if (table != null && table.Columns.Contains(phase.Name))
                    {
                        return true;
                    }
                }

                return false;
            }

            /// <summary>그 상태의 작업 글자 — 그리드 칸은 <c>Job Start 2026-11-22 08:30</c>, 인디케이터는 <c>Job Start 11-22 08:30</c>(일시 형식을 받는다).</summary>
            internal string CellText(DataRow row, int phase, string format)
            {
                return JobCaptionPrefix + PhaseNames[phase] + " " + TimeTextOf(row, this.phases[phase].Name, format);
            }

            /// <summary>가장 뒤 단계 — 종료(2) → 시작(1) → 준비(0) 순으로 값이 있는 첫 칸. 없으면 -1.</summary>
            internal int LatestPhase(DataRow row)
            {
                for (int index = this.phases.Length - 1; index >= 0; index--)
                {
                    if (CellOf(row, this.phases[index].Name).Length > 0)
                    {
                        return index;
                    }
                }

                return -1;
            }
        }

        private sealed class Mark
        {
            private readonly Field id;
            private readonly Field hold;
            private readonly Field scrap;

            internal Mark(Field id, Field hold, Field scrap)
            {
                this.id = id;
                this.hold = hold;
                this.scrap = scrap;
            }

            internal Field Id
            {
                get { return this.id; }
            }

            internal Field Hold
            {
                get { return this.hold; }
            }

            internal Field Scrap
            {
                get { return this.scrap; }
            }

            /// <summary>Id 칸의 배지 색 보조 칸.</summary>
            internal string ColorColumn
            {
                get { return this.id.Name + ColorSuffix; }
            }
        }

        /// <summary>
        /// 분할 레일의 줄 하나 — 점 판정 칸 · 묶음 키 칸들 · 끊는 칸들. 키 칸은 하나라도 비면 그 행이 어느 행과도 이어지지 않고,
        /// 끊는 칸은 값이 다르면 끊되 빈 값끼리는 같은 값이다.
        /// </summary>
        private sealed class RailLane
        {
            private readonly Field dot;
            private readonly Field[] keys;
            private readonly List<Field> splits = new List<Field>();
            private readonly string keyColumn;

            internal RailLane(Field dot, Field[] keys, string keyColumn)
            {
                this.dot = dot;
                this.keys = keys;
                this.keyColumn = keyColumn;
            }

            internal Field Dot
            {
                get { return this.dot; }
            }

            internal string KeyColumn
            {
                get { return this.keyColumn; }
            }

            internal void AddSplits(Field[] fields)
            {
                this.splits.AddRange(fields);
            }

            /// <summary>묶음 키 — 키 칸의 값에 끊는 칸의 값을 이은 것. 키 칸이 하나라도 비면 빈 글자(어느 행과도 이어지지 않는다).</summary>
            internal string KeyOf(DataRow row)
            {
                List<string> parts = new List<string>();

                foreach (Field key in this.keys)
                {
                    string value = CellOf(row, key.Name);

                    if (value.Length == 0)
                    {
                        return string.Empty;
                    }

                    parts.Add(value);
                }

                foreach (Field split in this.splits)
                {
                    parts.Add(CellOf(row, split.Name));
                }

                return string.Join(RailKeySeparator, parts.ToArray());
            }
        }

        /// <summary>한 번의 조회에 쓰는 배지 색 — 진행(강조색) · 준비(옅은 파랑) · 실패 · Scrap(옅은 빨강) · Hold(옅은 노랑) · 글자만(투명 바탕).</summary>
        private sealed class BadgeColors
        {
            internal readonly string Running;
            internal readonly string Ready;
            internal readonly string Failed;
            internal readonly string Held;
            internal readonly string Plain;

            internal BadgeColors(string running, string ready, string failed, string held, string plain)
            {
                this.Running = running;
                this.Ready = ready;
                this.Failed = failed;
                this.Held = held;
                this.Plain = plain;
            }
        }

        private sealed class ShownCell
        {
            private readonly string column;
            private readonly string band;

            internal ShownCell(string column, string band)
            {
                this.column = column;
                this.band = band;
            }

            internal string Column
            {
                get { return this.column; }
            }

            internal string Band
            {
                get { return this.band; }
            }
        }
    }
}
