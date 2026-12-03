using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal static class RequestFlowRows
    {
        internal const int OverHours = 72;
        internal const string TimeFormat = "MM-dd HH:mm";
        internal const string ColorSuffix = "_COLOR";
        internal const string PassedMark = "✓";
        internal const string FailedMark = "✕";
        internal const string RunningMark = "●";
        internal const string WaitingMark = "○";
        internal const string SkippedMark = "—";
        internal const string NoResultText = "No result";
        internal const string LotKeyColumn = "FLOW_LOT_KEY";
        internal const string NoLotPrefix = "\u001E";
        internal const int BandSerialLimit = 4;

        private const int CreatedDate = 4;
        private const int ExchangeStep = 4;
        private const int ScrapStep = 8;
        private const double OverMinutes = OverHours * 60d;

        internal static readonly string[] StepColumns =
        {
            "FLOW_ACCEPT", "FLOW_SENT", "FLOW_ARRIVED", "FLOW_CREATED", "FLOW_EXCHANGE", "FLOW_PREP_AH", "FLOW_FIB_AH", "FLOW_TEM_AH", "FLOW_SCRAP"
        };

        internal static readonly string[] StepCaptions = { "Accept", "Sent", "Arrived", "Created", "Exchange", "Prep AH", "FIB AH", "TEM AH", "Scrap" };

        internal static string FailValue
        {
            get { return Schemas.Wafer.JudgeRslt.Fail.Value; }
        }

        internal static string HereColor
        {
            get { return SemanticColors.Of(SemanticKind.Info); }
        }

        internal static string OverColor
        {
            get { return SemanticColors.GetAgingRamp()[2]; }
        }

        internal static string FailColor
        {
            get { return SemanticColors.Of(SemanticKind.Error); }
        }

        internal static string NoResultColor
        {
            get { return SemanticColors.Of(SemanticKind.Neutral); }
        }

        internal static Field[] Copied()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[] { entity.ReqSerialNo, entity.LotId, entity.RemakeType, entity.ReqSubSerialNo, entity.WfId, entity.SampleNm };
        }

        internal static ModernDataGridColumn[] StepDefinitions()
        {
            ModernDataGridColumn[] columns = new ModernDataGridColumn[StepColumns.Length];

            for (int index = 0; index < StepColumns.Length; index++)
            {
                ModernDataGridColumn column = new ModernDataGridColumn(StepColumns[index], StepCaptions[index]);
                column.Kind = GridColumnKind.Badge;
                column.BadgeColorMember = StepColumns[index] + ColorSuffix;
                column.BadgeShape = ChipShape.Pill;
                column.AllowFilter = false;
                column.TextAlignment = GridTextAlignment.Left;
                columns[index] = column;
            }

            return columns;
        }

        internal static DataTable BuildList(DataTable received, DateTime asOf)
        {
            DataTable list = new DataTable("RequestFlowList");
            list.Locale = CultureInfo.InvariantCulture;

            foreach (Field field in Copied())
            {
                list.Columns.Add(field.Name, received.Columns.Contains(field.Name) ? received.Columns[field.Name].DataType : typeof(string));
            }

            foreach (string name in StepColumns)
            {
                list.Columns.Add(name, typeof(string));
                list.Columns.Add(name + ColorSuffix, typeof(string));
            }

            list.Columns.Add(LotKeyColumn, typeof(string));

            foreach (LotFlow lot in Lots(LiveRows(received.Rows), asOf))
            {
                foreach (RequestFlow flow in lot.Requests)
                {
                    for (int index = 0; index < flow.Rows.Count; index++)
                    {
                        DataRow source = flow.Rows[index];
                        DataRow added = list.NewRow();

                        foreach (Field field in Copied())
                        {
                            if (received.Columns.Contains(field.Name))
                            {
                                added[field.Name] = source[field.Name];
                            }
                        }

                        for (int step = 0; step < StepColumns.Length; step++)
                        {
                            StepCell cell = flow.Cells[index][step];
                            added[StepColumns[step]] = cell.Text;
                            added[StepColumns[step] + ColorSuffix] = cell.Color;
                        }

                        added[LotKeyColumn] = lot.Key;
                        list.Rows.Add(added);
                    }
                }
            }

            list.AcceptChanges();
            return list;
        }

        internal static List<LotFlow> Lots(IEnumerable<DataRow> rows, DateTime asOf)
        {
            Dictionary<string, LotFlow> index = new Dictionary<string, LotFlow>(StringComparer.Ordinal);
            List<LotFlow> lots = new List<LotFlow>();

            foreach (RequestFlow flow in Flows(rows, asOf))
            {
                string lotId = Schemas.RequestReport.LotId.Text(flow.Rows[0]);
                string key = lotId.Length > 0 ? lotId : NoLotPrefix + flow.SerialNo;
                LotFlow lot;

                if (!index.TryGetValue(key, out lot))
                {
                    lot = new LotFlow(key, lotId);
                    index[key] = lot;
                    lots.Add(lot);
                }

                lot.Requests.Add(flow);
            }

            foreach (LotFlow lot in lots)
            {
                lot.Requests.Sort(CompareRequestTimes);
            }

            lots.Sort(CompareLots);
            return lots;
        }

        internal static List<GridRowBand> Bands(IList<DataRow> shown, IEnumerable<DataRow> all, DateTime asOf)
        {
            Dictionary<string, LotFlow> full = new Dictionary<string, LotFlow>(StringComparer.Ordinal);

            foreach (LotFlow lot in Lots(all, asOf))
            {
                full[lot.Key] = lot;
            }

            List<GridRowBand> bands = new List<GridRowBand>();

            foreach (LotFlow lot in Lots(shown, asOf))
            {
                LotFlow whole;

                if (!full.TryGetValue(lot.Key, out whole))
                {
                    whole = lot;
                }

                bands.Add(BandOf(lot, whole));
            }

            return bands;
        }

        private static GridRowBand BandOf(LotFlow lot, LotFlow whole)
        {
            GridRowBand band = new GridRowBand(lot.Key);
            band.Dimmed = whole.Done;
            band.Title(lot.LotId.Length > 0 ? lot.LotId : "No Lot Id");

            for (int index = 0; index < lot.Requests.Count && index < BandSerialLimit; index++)
            {
                RequestFlow flow = lot.Requests[index];
                bool added = lot.LotId.Length > 0 && !string.Equals(whole.FirstSerial, flow.SerialNo, StringComparison.Ordinal);
                band.Tag(added ? flow.SerialNo + " Added" : flow.SerialNo, added ? SemanticKind.Warning : SemanticKind.Neutral);
            }

            if (lot.Requests.Count > BandSerialLimit)
            {
                band.Note("+" + Number(lot.Requests.Count - BandSerialLimit));
            }

            int lamellas = 0;
            List<DataRow> rows = new List<DataRow>();
            List<ModernStepState> states = new List<ModernStepState>();

            foreach (RequestFlow flow in lot.Requests)
            {
                lamellas += flow.Rows.Count;
                rows.AddRange(flow.Rows);

                for (int index = 0; index < flow.Rows.Count; index++)
                {
                    states.Add(StateOf(flow.Rows[index], flow.Cells[index]));
                }
            }

            band.Strong(Number(lot.Requests.Count)).Note(lot.Requests.Count == 1 ? "request" : "requests");
            band.Strong(Number(lamellas)).Note(lamellas == 1 ? "lamella" : "lamellas");
            FailCount[] fails = FailsOf(rows);
            string[] names = { "Chip fail ", "Lamella fail ", "Analysis fail " };

            for (int index = 0; index < fails.Length; index++)
            {
                if (fails[index].Failed > 0)
                {
                    band.Tag(names[index] + Number(fails[index].Failed), SemanticKind.Error);
                }
            }

            StepCell longest = null;
            string longestStep = string.Empty;

            foreach (RequestFlow flow in lot.Requests)
            {
                foreach (StepCell[] line in flow.Cells)
                {
                    for (int step = 0; step < line.Length; step++)
                    {
                        if (line[step].Minutes >= 0d && (longest == null || line[step].Minutes > longest.Minutes))
                        {
                            longest = line[step];
                            longestStep = StepCaptions[step];
                        }
                    }
                }
            }

            if (longest != null)
            {
                band.Tag(longestStep + " " + longest.Text, longest.Over ? SemanticKind.Warning : SemanticKind.Info);
            }

            band.Steps(states.ToArray());
            int scrapped = 0;

            foreach (RequestFlow flow in whole.Requests)
            {
                scrapped += flow.Scrapped ? 1 : 0;
            }

            band.Spacer().Note("Scrap").Strong(Number(scrapped) + " / " + Number(whole.Requests.Count));
            return band;
        }

        private static ModernStepState StateOf(DataRow row, StepCell[] cells)
        {
            bool current = false;

            foreach (StepCell cell in cells)
            {
                if (cell.Text.StartsWith(FailedMark, StringComparison.Ordinal))
                {
                    return ModernStepState.Failed;
                }

                current = current || cell.Minutes >= 0d;
            }

            if (current)
            {
                return ModernStepState.Current;
            }

            bool done = TimeOf(row, Schemas.RequestReport.ScrapTm).HasValue || Schemas.RequestReport.TemAnalysisRslt.Text(row).Length > 0;
            return done ? ModernStepState.Completed : ModernStepState.Pending;
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static int CompareRequestTimes(RequestFlow left, RequestFlow right)
        {
            DateTime? a = FirstTime(left.Rows, Schemas.RequestReport.ReqTm);
            DateTime? b = FirstTime(right.Rows, Schemas.RequestReport.ReqTm);

            if (a.HasValue != b.HasValue)
            {
                return a.HasValue ? -1 : 1;
            }

            int order = a.HasValue ? a.Value.CompareTo(b.Value) : 0;
            return order != 0 ? order : string.CompareOrdinal(left.SerialNo, right.SerialNo);
        }

        private static int CompareLots(LotFlow left, LotFlow right)
        {
            if (left.Done != right.Done)
            {
                return left.Done ? 1 : -1;
            }

            int order = right.LongestMinutes.CompareTo(left.LongestMinutes);
            return order != 0 ? order : string.CompareOrdinal(left.Key, right.Key);
        }

        internal static List<RequestFlow> Flows(IEnumerable<DataRow> rows, DateTime asOf)
        {
            List<RequestFlow> flows = new List<RequestFlow>();

            foreach (KeyValuePair<string, List<DataRow>> request in GroupBy(rows, Schemas.RequestReport.ReqSerialNo))
            {
                flows.Add(FlowOf(request.Key, request.Value, asOf));
            }

            return flows;
        }

        internal static string SerialKey(DataRow row)
        {
            return KeyOf(row, Schemas.RequestReport.ReqSerialNo);
        }

        internal static RequestFlow FlowOf(string serialNo, List<DataRow> rows, DateTime asOf)
        {
            Field[] dates = Dates();
            DateTime?[] times = new DateTime?[dates.Length];

            for (int index = 0; index < dates.Length; index++)
            {
                times[index] = FirstTime(rows, dates[index]);
            }

            RequestFlow flow = new RequestFlow(serialNo, IsScrapped(rows));
            List<KeyValuePair<string, List<DataRow>>> rounds = Rounds(rows);

            for (int roundIndex = 0; roundIndex < rounds.Count; roundIndex++)
            {
                List<DataRow> members = new List<DataRow>(rounds[roundIndex].Value);
                members.Sort(CompareSubs);
                DateTime? roundStart = roundIndex == 0 ? times[CreatedDate] : RoundStart(rounds[roundIndex].Value);

                foreach (DataRow row in members)
                {
                    StepCell[] cells = NewCells();

                    DateTime? scrapped = TimeOf(row, Schemas.RequestReport.ScrapTm);

                    if (flow.Rows.Count == 0)
                    {
                        LogisticsCells(times, flow.Scrapped, asOf, cells);
                    }

                    if (times[CreatedDate].HasValue)
                    {
                        ProcessCells(row, roundStart, scrapped.HasValue, asOf, cells);
                    }

                    if (scrapped.HasValue)
                    {
                        cells[ScrapStep] = Passed(scrapped);
                    }

                    flow.Add(row, cells);
                }
            }

            return flow;
        }

        internal static Field[][] Jobs()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[]
            {
                new[] { entity.ExchangePrepTm, entity.ExchangeStartTm, entity.ExchangeEndTm },
                new[] { entity.PrepPrepTm, entity.PrepStartTm, entity.PrepEndTm },
                new[] { entity.FibPrepTm, entity.FibStartTm, entity.FibEndTm },
                new[] { entity.TemPrepTm, entity.TemStartTm, entity.TemEndTm }
            };
        }

        internal static Field[] Dates()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[] { entity.ReqTm, entity.RecptTm, entity.SendTm, entity.ArrivalTm, entity.CreateTm };
        }

        internal static Field[] Judges()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[] { entity.PrepJudgeRslt, entity.FibJudgeRslt, entity.TemAnalysisRslt };
        }

        internal static DateTime? TimeOf(DataRow row, Field field)
        {
            if (row == null || !row.Table.Columns.Contains(field.Name))
            {
                return null;
            }

            object value = row[field.Name];

            if (value is DateTime)
            {
                return (DateTime)value;
            }

            DateTime parsed;
            string text = field.Text(row);
            return text.Length > 0 && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)
                    ? parsed
                    : (DateTime?)null;
        }

        internal static string TimeText(DateTime? time)
        {
            return time.HasValue ? time.Value.ToString(TimeFormat, CultureInfo.InvariantCulture) : string.Empty;
        }

        internal static string SpanText(TimeSpan span)
        {
            long minutes = Math.Max(0L, (long)Math.Floor(span.TotalMinutes));
            long days = minutes / 1440L;
            long hours = (minutes % 1440L) / 60L;
            long rest = minutes % 60L;

            if (days > 0L)
            {
                return days.ToString(CultureInfo.InvariantCulture) + "d " + hours.ToString(CultureInfo.InvariantCulture) + "h";
            }

            if (hours > 0L)
            {
                return hours.ToString(CultureInfo.InvariantCulture) + "h " + rest.ToString(CultureInfo.InvariantCulture) + "m";
            }

            return rest.ToString(CultureInfo.InvariantCulture) + "m";
        }

        internal static string ChipKey(DataRow row)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            string wafer = entity.WfId.Text(row);
            return wafer.Length == 0
                    ? string.Empty
                    : entity.ReqSerialNo.Text(row) + "\u001F" + entity.RemakeType.Text(row) + "\u001F" + wafer + "\u001F" + entity.SampleNm.Text(row);
        }

        internal static string WaferKey(DataRow row)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            string wafer = entity.WfId.Text(row);
            return wafer.Length == 0
                    ? string.Empty
                    : entity.ReqSerialNo.Text(row) + "\u001F" + entity.RemakeType.Text(row) + "\u001F" + wafer;
        }

        internal static bool IsFail(DataRow row, Field judge)
        {
            return string.Equals(judge.Text(row), FailValue, StringComparison.Ordinal);
        }

        internal static List<KeyValuePair<string, List<DataRow>>> Rounds(IEnumerable<DataRow> rows)
        {
            List<KeyValuePair<string, List<DataRow>>> rounds = GroupBy(rows, Schemas.RequestReport.RemakeType);
            rounds.Sort(delegate (KeyValuePair<string, List<DataRow>> left, KeyValuePair<string, List<DataRow>> right)
            {
                return string.CompareOrdinal(left.Key, right.Key);
            });
            return rounds;
        }

        internal static bool IsScrapped(List<DataRow> rows)
        {
            if (rows.Count == 0)
            {
                return false;
            }

            foreach (DataRow row in rows)
            {
                if (!TimeOf(row, Schemas.RequestReport.ScrapTm).HasValue)
                {
                    return false;
                }
            }

            return true;
        }

        internal static DateTime? RoundStart(List<DataRow> rows)
        {
            DateTime? prep = FirstTime(rows, Schemas.RequestReport.ExchangePrepTm);

            if (prep.HasValue)
            {
                return prep;
            }

            DateTime? first = null;

            foreach (Field[] job in Jobs())
            {
                foreach (Field field in job)
                {
                    DateTime? time = FirstTime(rows, field);

                    if (time.HasValue && (!first.HasValue || time.Value < first.Value))
                    {
                        first = time;
                    }
                }
            }

            return first;
        }

        internal static DateTime? FirstTime(IEnumerable<DataRow> rows, Field field)
        {
            DateTime? first = null;

            foreach (DataRow row in rows)
            {
                DateTime? time = TimeOf(row, field);

                if (time.HasValue && (!first.HasValue || time.Value < first.Value))
                {
                    first = time;
                }
            }

            return first;
        }

        internal static List<KeyValuePair<string, List<DataRow>>> GroupBy(IEnumerable<DataRow> rows, Field field)
        {
            List<KeyValuePair<string, List<DataRow>>> groups = new List<KeyValuePair<string, List<DataRow>>>();
            Dictionary<string, List<DataRow>> index = new Dictionary<string, List<DataRow>>(StringComparer.Ordinal);

            foreach (DataRow row in rows)
            {
                string key = KeyOf(row, field);
                List<DataRow> members;

                if (!index.TryGetValue(key, out members))
                {
                    members = new List<DataRow>();
                    index[key] = members;
                    groups.Add(new KeyValuePair<string, List<DataRow>>(key, members));
                }

                members.Add(row);
            }

            return groups;
        }

        internal static FailCount[] FailsOf(IEnumerable<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            FailCount[] fails = { new FailCount(), new FailCount(), new FailCount() };
            Dictionary<string, List<DataRow>> chips = new Dictionary<string, List<DataRow>>(StringComparer.Ordinal);
            List<string> chipOrder = new List<string>();

            foreach (DataRow row in rows)
            {
                string chip = ChipKey(row);

                if (chip.Length > 0)
                {
                    List<DataRow> members;

                    if (!chips.TryGetValue(chip, out members))
                    {
                        members = new List<DataRow>();
                        chips[chip] = members;
                        chipOrder.Add(chip);
                    }

                    members.Add(row);
                }

                fails[1].Add(row, entity.FibJudgeRslt);
                fails[2].Add(row, entity.TemAnalysisRslt);
            }

            foreach (string chip in chipOrder)
            {
                fails[0].AddChip(chips[chip], entity.PrepJudgeRslt);
            }

            return fails;
        }

        internal static List<DataRow> LiveRows(IEnumerable rows)
        {
            List<DataRow> live = new List<DataRow>();

            foreach (DataRow row in rows)
            {
                if (row.RowState != DataRowState.Deleted)
                {
                    live.Add(row);
                }
            }

            return live;
        }

        private static void LogisticsCells(DateTime?[] times, bool scrapped, DateTime asOf, StepCell[] cells)
        {
            int waitingAt = -1;
            DateTime? since = null;

            if (!times[CreatedDate].HasValue && !scrapped)
            {
                int last = -1;

                for (int index = 0; index < times.Length; index++)
                {
                    if (times[index].HasValue)
                    {
                        last = index;
                    }
                }

                waitingAt = Math.Max(1, Math.Min(last + 1, CreatedDate));
                since = last >= 0 ? times[last] : null;
            }

            for (int index = 1; index <= CreatedDate; index++)
            {
                if (times[index].HasValue)
                {
                    cells[index - 1] = Passed(times[index]);
                }
                else if (index == waitingAt)
                {
                    cells[index - 1] = Here(false, since, asOf);
                }
                else if (HasLater(times, index))
                {
                    cells[index - 1] = new StepCell(SkippedMark, string.Empty, -1d);
                }
            }
        }

        private static void ProcessCells(DataRow row, DateTime? roundStart, bool scrapped, DateTime asOf, StepCell[] cells)
        {
            Field[][] jobs = Jobs();
            Field[] judges = Judges();
            DateTime? previous = roundStart;

            for (int index = 0; index < jobs.Length; index++)
            {
                int step = ExchangeStep + index;
                DateTime? start = TimeOf(row, jobs[index][1]);
                DateTime? end = TimeOf(row, jobs[index][2]);
                Field judge = index == 0 ? null : judges[index - 1];
                bool decided = judge == null ? end.HasValue : judge.Text(row).Length > 0;

                if (decided)
                {
                    if (judge != null && IsFail(row, judge))
                    {
                        cells[step] = new StepCell(MarkedDate(FailedMark, end), FailColor, -1d);
                        return;
                    }

                    cells[step] = Passed(end);
                    previous = end.HasValue ? end : previous;
                    continue;
                }

                if (end.HasValue)
                {
                    cells[step] = new StepCell(NoResultText, NoResultColor, -1d);
                    return;
                }

                if (!scrapped)
                {
                    cells[step] = Here(start.HasValue, previous.HasValue ? previous : start, asOf);
                }

                return;
            }
        }

        private static StepCell Passed(DateTime? time)
        {
            return new StepCell(MarkedDate(PassedMark, time), string.Empty, -1d);
        }

        private static StepCell Here(bool running, DateTime? since, DateTime asOf)
        {
            string mark = running ? RunningMark : WaitingMark;

            if (!since.HasValue)
            {
                return new StepCell(mark, HereColor, 0d);
            }

            double minutes = Math.Max(0d, (asOf - since.Value).TotalMinutes);
            return new StepCell(mark + " " + SpanText(TimeSpan.FromMinutes(minutes)), minutes > OverMinutes ? OverColor : HereColor, minutes);
        }

        private static string MarkedDate(string mark, DateTime? time)
        {
            return time.HasValue ? mark + " " + time.Value.ToString(TimeFormat, CultureInfo.InvariantCulture) : mark;
        }

        private static bool HasLater(DateTime?[] times, int index)
        {
            for (int later = index + 1; later < times.Length; later++)
            {
                if (times[later].HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        private static StepCell[] NewCells()
        {
            StepCell[] cells = new StepCell[StepColumns.Length];

            for (int index = 0; index < cells.Length; index++)
            {
                cells[index] = StepCell.Empty;
            }

            return cells;
        }

        private static int CompareSubs(DataRow left, DataRow right)
        {
            Field sub = Schemas.RequestReport.ReqSubSerialNo;
            return string.CompareOrdinal(sub.Text(left), sub.Text(right));
        }

        private static string KeyOf(DataRow row, Field field)
        {
            if (row == null || !row.Table.Columns.Contains(field.Name))
            {
                return string.Empty;
            }

            object value = row[field.Name];
            return value == null || value == DBNull.Value ? string.Empty : value.ToString();
        }

        internal sealed class StepCell
        {
            internal static readonly StepCell Empty = new StepCell(string.Empty, string.Empty, -1d);

            internal StepCell(string text, string color, double minutes)
            {
                this.Text = text;
                this.Color = color;
                this.Minutes = minutes;
            }

            internal string Text { get; private set; }

            internal string Color { get; private set; }

            internal double Minutes { get; private set; }

            internal bool Over
            {
                get { return this.Minutes > OverMinutes; }
            }
        }

        internal sealed class RequestFlow
        {
            private readonly List<DataRow> rows = new List<DataRow>();
            private readonly List<StepCell[]> cells = new List<StepCell[]>();

            internal RequestFlow(string serialNo, bool scrapped)
            {
                this.SerialNo = serialNo;
                this.Scrapped = scrapped;
            }

            internal string SerialNo { get; private set; }

            internal bool Scrapped { get; private set; }

            internal IList<DataRow> Rows
            {
                get { return this.rows; }
            }

            internal IList<StepCell[]> Cells
            {
                get { return this.cells; }
            }

            internal double LongestMinutes
            {
                get
                {
                    double longest = 0d;

                    foreach (StepCell[] line in this.cells)
                    {
                        foreach (StepCell cell in line)
                        {
                            longest = Math.Max(longest, cell.Minutes);
                        }
                    }

                    return longest;
                }
            }

            internal bool Over
            {
                get
                {
                    foreach (StepCell[] line in this.cells)
                    {
                        foreach (StepCell cell in line)
                        {
                            if (cell.Over)
                            {
                                return true;
                            }
                        }
                    }

                    return false;
                }
            }

            internal void Add(DataRow row, StepCell[] line)
            {
                this.rows.Add(row);
                this.cells.Add(line);
            }
        }

        internal sealed class FailCount
        {
            internal int Decided { get; private set; }

            internal int Failed { get; private set; }

            internal void Add(DataRow row, Field judge)
            {
                if (judge.Text(row).Length == 0)
                {
                    return;
                }

                this.Decided++;

                if (IsFail(row, judge))
                {
                    this.Failed++;
                }
            }

            internal void AddChip(List<DataRow> rows, Field judge)
            {
                bool decided = false;
                bool failed = false;

                foreach (DataRow row in rows)
                {
                    decided = decided || judge.Text(row).Length > 0;
                    failed = failed || IsFail(row, judge);
                }

                if (decided)
                {
                    this.Decided++;
                }

                if (failed)
                {
                    this.Failed++;
                }
            }
        }

        internal sealed class LotFlow
        {
            private readonly List<RequestFlow> requests = new List<RequestFlow>();

            internal LotFlow(string key, string lotId)
            {
                this.Key = key;
                this.LotId = lotId;
            }

            internal string Key { get; private set; }

            internal string LotId { get; private set; }

            internal List<RequestFlow> Requests
            {
                get { return this.requests; }
            }

            internal string FirstSerial
            {
                get { return this.requests.Count > 0 ? this.requests[0].SerialNo : string.Empty; }
            }

            internal bool Done
            {
                get
                {
                    foreach (RequestFlow flow in this.requests)
                    {
                        if (!flow.Scrapped)
                        {
                            return false;
                        }
                    }

                    return this.requests.Count > 0;
                }
            }

            internal bool Over
            {
                get
                {
                    foreach (RequestFlow flow in this.requests)
                    {
                        if (flow.Over)
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }

            internal double LongestMinutes
            {
                get
                {
                    double longest = 0d;

                    foreach (RequestFlow flow in this.requests)
                    {
                        longest = Math.Max(longest, flow.LongestMinutes);
                    }

                    return longest;
                }
            }
        }
    }
}
