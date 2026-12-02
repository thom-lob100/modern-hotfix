using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal static class RequestFlowRows
    {
        internal const string StepTimeFormat = "MM-dd HH:mm";
        internal const int StageCount = 9;
        internal const int ExchangeStage = 5;
        internal const int PrepStage = 6;
        internal const int FibStage = 7;
        internal const int TemStage = 8;
        internal const string StateWaiting = "Waiting";
        internal const string StateRunning = "Running";
        internal const string StateNoResult = "No result";
        internal const string StateEndedWithFail = "Ended with a fail";
        internal const string StateDone = "Done";

        internal const string NowColumn = "FLOW_NOW";
        internal const string TimeAtStepColumn = "FLOW_TIME_AT_STEP";
        internal const string SinceRequestColumn = "FLOW_SINCE_REQUEST";
        internal const string LamellasColumn = "FLOW_LAMELLAS";
        internal const string ChipFailColumn = "FLOW_CHIP_FAIL";
        internal const string LamellaFailColumn = "FLOW_LAMELLA_FAIL";
        internal const string AnalysisFailColumn = "FLOW_ANALYSIS_FAIL";

        internal static readonly string[] StepNames = { "Request", "Accept", "Sent", "Arrived", "Created", "Exchange", "Prep AH", "FIB AH", "TEM" };

        internal static string FailValue
        {
            get { return Schemas.Wafer.JudgeRslt.Fail.Value; }
        }

        internal static ModernDataGridColumn[] ListDefinitions()
        {
            return new[]
            {
                ListColumn(NowColumn, "Now", "round · step · state"),
                ListColumn(TimeAtStepColumn, "Time at step", "since previous step done"),
                ListColumn(SinceRequestColumn, "Since request", "done: lead time"),
                ListColumn(LamellasColumn, "Lamellas", "made / in FIB AH / subs"),
                ListColumn(ChipFailColumn, "Chip fail", "count · sub no."),
                ListColumn(LamellaFailColumn, "Lamella fail", "count · sub no."),
                ListColumn(AnalysisFailColumn, "Analysis fail", "count · sub no.")
            };
        }

        internal static string[] ListColumnNames()
        {
            return new[] { NowColumn, TimeAtStepColumn, SinceRequestColumn, LamellasColumn, ChipFailColumn, LamellaFailColumn, AnalysisFailColumn };
        }

        internal static DataTable BuildList(DataTable received, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataTable list = new DataTable("RequestFlowList");
            list.Locale = CultureInfo.InvariantCulture;
            list.Columns.Add(entity.ReqSerialNo.Name, typeof(string));
            list.Columns.Add(entity.LotId.Name, typeof(string));

            foreach (string name in ListColumnNames())
            {
                list.Columns.Add(name, typeof(object));
            }

            List<DataRow> rows = new List<DataRow>();

            foreach (DataRow row in received.Rows)
            {
                if (row.RowState != DataRowState.Deleted)
                {
                    rows.Add(row);
                }
            }

            List<RequestLine> lines = new List<RequestLine>();
            double longest = 0d;

            foreach (KeyValuePair<string, List<DataRow>> request in GroupBy(rows, entity.ReqSerialNo))
            {
                RequestLine line = new RequestLine(request.Key, request.Value, asOf);
                lines.Add(line);

                if (!line.Done)
                {
                    longest = Math.Max(longest, line.LongestMinutes);
                }
            }

            lines.Sort(CompareLines);

            foreach (RequestLine line in lines)
            {
                DataRow added = list.NewRow();
                added[entity.ReqSerialNo.Name] = line.SerialNo;
                added[entity.LotId.Name] = line.Lot;
                added[NowColumn] = line.NowParts();
                added[TimeAtStepColumn] = line.TimeParts(longest);
                added[SinceRequestColumn] = line.SinceParts();
                added[LamellasColumn] = line.LamellaParts();
                added[ChipFailColumn] = line.FailParts(0);
                added[LamellaFailColumn] = line.FailParts(1);
                added[AnalysisFailColumn] = line.FailParts(2);
                list.Rows.Add(added);
            }

            list.AcceptChanges();
            return list;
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
            return time.HasValue ? time.Value.ToString(StepTimeFormat, CultureInfo.InvariantCulture) : string.Empty;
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

        internal static bool IsFail(DataRow row, Field judge)
        {
            return string.Equals(judge.Text(row), FailValue, StringComparison.Ordinal);
        }

        internal static bool IsFailed(DataRow row)
        {
            foreach (Field judge in Judges())
            {
                if (IsFail(row, judge))
                {
                    return true;
                }
            }

            return false;
        }

        internal static bool IsPassed(DataRow row)
        {
            return !IsFailed(row) && Schemas.RequestReport.TemAnalysisRslt.Text(row).Length > 0;
        }

        internal static bool IsOpen(DataRow row)
        {
            return !IsFailed(row) && !IsPassed(row);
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

        internal static bool IsDone(List<DataRow> rows)
        {
            if (rows.Count == 0)
            {
                return false;
            }

            foreach (DataRow row in rows)
            {
                if (IsOpen(row))
                {
                    return false;
                }
            }

            List<KeyValuePair<string, List<DataRow>>> rounds = Rounds(rows);

            foreach (DataRow row in rounds[rounds.Count - 1].Value)
            {
                if (!IsPassed(row))
                {
                    return false;
                }
            }

            return true;
        }

        internal static List<Position> Positions(List<DataRow> rows)
        {
            List<Position> positions = new List<Position>();

            if (rows.Count == 0 || IsDone(rows))
            {
                return positions;
            }

            Field[] dates = Dates();
            DateTime?[] times = new DateTime?[dates.Length];
            int last = -1;

            for (int index = 0; index < dates.Length; index++)
            {
                times[index] = FirstTime(rows, dates[index]);

                if (times[index].HasValue)
                {
                    last = index;
                }
            }

            if (!times[dates.Length - 1].HasValue)
            {
                int stage = Math.Min(last + 1, dates.Length - 1);
                positions.Add(new Position(string.Empty, stage, StateWaiting, last >= 0 ? times[last] : null));
                return positions;
            }

            List<KeyValuePair<string, List<DataRow>>> rounds = Rounds(rows);
            Field[][] jobs = Jobs();

            for (int roundIndex = 0; roundIndex < rounds.Count; roundIndex++)
            {
                List<DataRow> open = new List<DataRow>();

                foreach (DataRow row in rounds[roundIndex].Value)
                {
                    if (IsOpen(row))
                    {
                        open.Add(row);
                    }
                }

                if (open.Count == 0)
                {
                    continue;
                }

                int stage = TemStage;
                DataRow at = open[0];

                foreach (DataRow row in open)
                {
                    int current = StageOf(row);

                    if (current < stage)
                    {
                        stage = current;
                        at = row;
                    }
                }

                Field[] job = jobs[stage - ExchangeStage];
                string state = job[2].Text(at).Length > 0 ? StateNoResult
                        : job[1].Text(at).Length > 0 ? StateRunning
                        : StateWaiting;
                DateTime? since = stage == ExchangeStage
                        ? (roundIndex == 0 ? times[dates.Length - 1] : RoundStart(rounds[roundIndex].Value))
                        : LatestOf(rounds[roundIndex].Value, jobs[stage - ExchangeStage - 1][2]);
                positions.Add(new Position(rounds[roundIndex].Key, stage, state, since));
            }

            if (positions.Count == 0)
            {
                KeyValuePair<string, List<DataRow>> final = rounds[rounds.Count - 1];
                positions.Add(new Position(final.Key, -1, StateEndedWithFail, LatestEnd(final.Value)));
            }

            return positions;
        }

        internal static int StageOf(DataRow row)
        {
            RequestReportEntity entity = Schemas.RequestReport;

            if (entity.ExchangeEndTm.Text(row).Length == 0)
            {
                return ExchangeStage;
            }

            if (entity.PrepJudgeRslt.Text(row).Length == 0)
            {
                return PrepStage;
            }

            return entity.FibJudgeRslt.Text(row).Length == 0 ? FibStage : TemStage;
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

        internal static DateTime? LatestEnd(IEnumerable<DataRow> rows)
        {
            DateTime? latest = null;

            foreach (Field[] job in Jobs())
            {
                latest = Later(latest, LatestOf(rows, job[2]));
            }

            return latest;
        }

        internal static DateTime? LatestOf(IEnumerable<DataRow> rows, Field field)
        {
            DateTime? latest = null;

            foreach (DataRow row in rows)
            {
                latest = Later(latest, TimeOf(row, field));
            }

            return latest;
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

        private static ModernDataGridColumn ListColumn(string name, string caption, string bottom)
        {
            ModernDataGridColumn column = new ModernDataGridColumn(name, caption);
            column.Kind = GridColumnKind.Parts;
            column.AllowFilter = false;
            column.TextAlignment = GridTextAlignment.Left;
            column.BottomLabel = bottom;
            return column;
        }

        private static int CompareLines(RequestLine left, RequestLine right)
        {
            if (left.Done != right.Done)
            {
                return left.Done ? 1 : -1;
            }

            int order = right.LongestMinutes.CompareTo(left.LongestMinutes);
            return order != 0 ? order : string.CompareOrdinal(left.SerialNo, right.SerialNo);
        }

        private static DateTime? Later(DateTime? current, DateTime? candidate)
        {
            return candidate.HasValue && (!current.HasValue || candidate.Value > current.Value) ? candidate : current;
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

        internal sealed class Position
        {
            internal Position(string round, int stage, string state, DateTime? since)
            {
                this.Round = round;
                this.Stage = stage;
                this.State = state;
                this.Since = since;
            }

            internal string Round { get; private set; }

            internal int Stage { get; private set; }

            internal string State { get; private set; }

            internal DateTime? Since { get; private set; }
        }

        internal sealed class FailCount
        {
            private readonly List<string> subs = new List<string>();

            internal int Decided { get; private set; }

            internal int Failed { get; private set; }

            internal IList<string> Subs
            {
                get { return this.subs; }
            }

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
                    this.subs.Add(Schemas.RequestReport.ReqSubSerialNo.Text(row));
                }
            }

            internal void AddChip(List<DataRow> rows, Field judge)
            {
                bool decided = false;
                bool failed = false;

                foreach (DataRow row in rows)
                {
                    decided = decided || judge.Text(row).Length > 0;

                    if (IsFail(row, judge))
                    {
                        failed = true;
                        this.subs.Add(Schemas.RequestReport.ReqSubSerialNo.Text(row));
                    }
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

        private sealed class RequestLine
        {
            private readonly List<DataRow> rows;
            private readonly List<Position> positions;
            private readonly FailCount[] fails;
            private readonly DateTime asOf;
            private readonly DateTime? requested;

            internal RequestLine(string serialNo, List<DataRow> rows, DateTime asOf)
            {
                RequestReportEntity entity = Schemas.RequestReport;
                this.SerialNo = serialNo;
                this.rows = rows;
                this.asOf = asOf;
                this.Lot = string.Empty;

                foreach (DataRow row in rows)
                {
                    if (this.Lot.Length == 0)
                    {
                        this.Lot = entity.LotId.Text(row);
                    }
                }

                this.Done = IsDone(rows);
                this.positions = Positions(rows);
                this.fails = FailsOf(rows);
                this.requested = FirstTime(rows, entity.ReqTm);

                foreach (Position position in this.positions)
                {
                    this.LongestMinutes = Math.Max(this.LongestMinutes, this.MinutesAt(position));
                }
            }

            internal string SerialNo { get; private set; }

            internal string Lot { get; private set; }

            internal bool Done { get; private set; }

            internal double LongestMinutes { get; private set; }

            internal GridCellParts NowParts()
            {
                GridCellParts parts = new GridCellParts();

                if (this.Done)
                {
                    return parts.Note(StateDone);
                }

                for (int index = 0; index < this.positions.Count; index++)
                {
                    Position position = this.positions[index];

                    if (index > 0)
                    {
                        parts.NewLine();
                    }

                    if (position.Round.Length > 0)
                    {
                        parts.Tag(position.Round, SemanticKind.Neutral);
                    }

                    if (position.Stage < 0)
                    {
                        parts.Mark(ModernStepState.Failed).Text(position.State, SemanticKind.Error);
                        continue;
                    }

                    if (string.Equals(position.State, StateNoResult, StringComparison.Ordinal))
                    {
                        parts.Strong(StepNames[position.Stage]).Text(position.State, SemanticKind.Warning);
                        continue;
                    }

                    parts.Mark(string.Equals(position.State, StateRunning, StringComparison.Ordinal) ? ModernStepState.Current : ModernStepState.Pending)
                            .Strong(StepNames[position.Stage])
                            .Text(position.State);
                }

                return parts;
            }

            internal GridCellParts TimeParts(double longest)
            {
                GridCellParts parts = new GridCellParts();

                if (this.Done)
                {
                    return parts;
                }

                for (int index = 0; index < this.positions.Count; index++)
                {
                    Position position = this.positions[index];

                    if (index > 0)
                    {
                        parts.NewLine();
                    }

                    if (!position.Since.HasValue)
                    {
                        parts.Note("–");
                        continue;
                    }

                    double minutes = this.MinutesAt(position);
                    parts.Text(SpanText(TimeSpan.FromMinutes(minutes))).Bar(longest > 0d ? minutes / longest : 0d);
                }

                return parts;
            }

            internal GridCellParts SinceParts()
            {
                GridCellParts parts = new GridCellParts();

                if (!this.requested.HasValue)
                {
                    return parts.Note("–");
                }

                if (this.Done)
                {
                    DateTime? end = LatestOf(this.rows, Schemas.RequestReport.TemEndTm);
                    return end.HasValue ? parts.Note(SpanText(end.Value - this.requested.Value)).Note("lead time") : parts.Note("–");
                }

                return parts.Text(SpanText(this.asOf - this.requested.Value));
            }

            internal GridCellParts LamellaParts()
            {
                RequestReportEntity entity = Schemas.RequestReport;
                int made = 0;
                int inFib = 0;

                foreach (DataRow row in this.rows)
                {
                    if (entity.LamellaWfId.Text(row).Length > 0)
                    {
                        made++;
                    }

                    if (IsOpen(row) && entity.CreateTm.Text(row).Length > 0 && StageOf(row) == FibStage)
                    {
                        inFib++;
                    }
                }

                string text = Number(made) + " / " + Number(inFib) + " / " + Number(this.rows.Count);
                return this.Done ? new GridCellParts().Note(text) : new GridCellParts().Text(text);
            }

            internal GridCellParts FailParts(int index)
            {
                FailCount count = this.fails[index];
                GridCellParts parts = new GridCellParts();

                if (count.Failed == 0)
                {
                    return parts.Note("–");
                }

                if (this.Done)
                {
                    return parts.Note(Number(count.Failed)).Note(string.Join(", ", count.Subs));
                }

                return parts.Text(Number(count.Failed), SemanticKind.Error).Note(string.Join(", ", count.Subs));
            }

            private double MinutesAt(Position position)
            {
                return position.Since.HasValue ? Math.Max(0d, (this.asOf - position.Since.Value).TotalMinutes) : 0d;
            }

            private static string Number(int value)
            {
                return value.ToString("N0", CultureInfo.InvariantCulture);
            }
        }
    }
}
