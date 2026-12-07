using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Common;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal static class RequestFlowRows
    {
        internal const int OverHours = 72;
        internal const string TimeFormat = "MM-dd HH:mm";
        internal const string UnreadTimesWhy = "Some time values in the response could not be read, so times and durations are missing.";
        internal const string UnreadTimesNext = "Copy the details and send them to support.";
        internal const string ToneSuffix = "_TONE";
        internal const string SerialColumn = "FLOW_SERIAL";
        internal const string SerialToneColumn = "FLOW_SERIAL_TONE";
        internal const string SerialTagColumn = "FLOW_SERIAL_TAG";
        internal const string RoundToneColumn = "FLOW_ROUND_TONE";
        internal const string WaferColumn = "FLOW_WAFER";
        internal const string WaferToneColumn = "FLOW_WAFER_TONE";
        internal const string AddedText = "Added";
        internal const string RoundWidthValues = "PR;RE1;RE2";
        internal const string StepWidthValues = "✕ 00-00 00:00";
        internal const string SecondRound = "RE1";
        internal const string ThirdRound = "RE2";
        internal const string PassedMark = "✓";
        internal const string FailedMark = "✕";
        internal const string RunningMark = "●";
        internal const string WaitingMark = "○";
        internal const string SkippedMark = "—";
        internal const string LotKeyColumn = "FLOW_LOT_KEY";
        internal const string NoLotPrefix = "\u001E";
        internal const int BandSerialLimit = 4;

        private const int CreatedDate = 4;
        private const int ExchangeStep = 4;
        private const int ScrapStep = 8;
        private const double OverMinutes = OverHours * 60d;
        private const string Separator = " · ";

        private static Field[][] jobFields;
        private static Field[] judgeFields;

        internal static readonly string[] StepColumns =
        {
            "FLOW_SENT", "FLOW_ARRIVED", "FLOW_ACCEPT", "FLOW_CREATED", "FLOW_EXCHANGE", "FLOW_PREP_AH", "FLOW_FIB_AH", "FLOW_TEM_AH", "FLOW_SCRAP"
        };

        internal static readonly string[] StepCaptions = { "Sent", "Arrived", "Accept", "Created", "Exchange", "Prep AH", "FIB AH", "TEM AH", "Scrap" };

        internal static string FailValue
        {
            get { return Schemas.Wafer.JudgeRslt.Fail.Value; }
        }

        internal static Field[] Copied()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[] { entity.ReqSerialNo, entity.RemakeType, entity.ReqSubSerialNo, entity.WfId, entity.SampleNm };
        }

        internal static ModernDataGridColumn[] ListDefinitions()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<ModernDataGridColumn> columns = new List<ModernDataGridColumn>();

            ModernDataGridColumn serial = Tone(SerialColumn, "Serial No", SerialToneColumn);
            serial.ToneTagMember = SerialTagColumn;
            serial.FilterMember = entity.ReqSerialNo.Name;
            serial.AllowFilter = true;
            columns.Add(serial);
            ModernDataGridColumn round = Tone(entity.RemakeType.Name, "Round", RoundToneColumn);
            round.BadgeWidthValues = RoundWidthValues;
            columns.Add(round);
            columns.Add(Tone(entity.ReqSubSerialNo.Name, "Sub No", string.Empty));
            columns.Add(Tone(WaferColumn, "Wafer Id", WaferToneColumn));
            columns.Add(Tone(entity.SampleNm.Name, "Sample", string.Empty));

            for (int index = 0; index < StepColumns.Length; index++)
            {
                ModernDataGridColumn step = Tone(StepColumns[index], StepCaptions[index], StepColumns[index] + ToneSuffix);
                step.LeftLine = true;
                step.BadgeWidthValues = StepWidthValues;
                columns.Add(step);
            }

            return columns.ToArray();
        }

        internal static string RoundTone(string round)
        {
            string value = (round ?? string.Empty).Trim();

            if (string.Equals(value, SecondRound, StringComparison.OrdinalIgnoreCase))
            {
                return GridTones.Tag2;
            }

            if (string.Equals(value, ThirdRound, StringComparison.OrdinalIgnoreCase))
            {
                return GridTones.Tag3;
            }

            return GridTones.Tag;
        }

        private static ModernDataGridColumn Tone(string name, string caption, string toneMember)
        {
            ModernDataGridColumn column = new ModernDataGridColumn(name, caption);
            column.Kind = GridColumnKind.Tone;
            column.ToneMember = toneMember;
            column.AllowFilter = false;
            column.TextAlignment = GridTextAlignment.Center;
            column.HeaderAlignment = GridTextAlignment.Center;
            return column;
        }

        internal static DataTable BuildList(DataTable received, DateTime asOf)
        {
            DataTable list = new DataTable("RequestFlowList");
            list.Locale = CultureInfo.InvariantCulture;

            foreach (Field field in Copied())
            {
                list.Columns.Add(field.Name, received.Columns.Contains(field.Name) ? received.Columns[field.Name].DataType : typeof(string));
            }

            foreach (string name in new[] { SerialColumn, SerialToneColumn, SerialTagColumn, RoundToneColumn, WaferColumn, WaferToneColumn })
            {
                list.Columns.Add(name, typeof(string));
            }

            foreach (string name in StepColumns)
            {
                list.Columns.Add(name, typeof(string));
                list.Columns.Add(name + ToneSuffix, typeof(string));
            }

            list.Columns.Add(LotKeyColumn, typeof(string));
            RequestReportEntity entity = Schemas.RequestReport;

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

                        if (index == 0)
                        {
                            added[SerialColumn] = flow.SerialNo;
                            added[SerialToneColumn] = GridTones.Strong;
                            added[SerialTagColumn] = lot.IsAdded(flow) ? AddedText : string.Empty;
                        }

                        string wafer = entity.WfId.Text(source);
                        added[RoundToneColumn] = RoundTone(entity.RemakeType.Text(source));
                        added[WaferColumn] = wafer.Length > 0 ? wafer : SkippedMark;
                        added[WaferToneColumn] = wafer.Length > 0 ? string.Empty : GridTones.Skip;

                        for (int step = 0; step < StepColumns.Length; step++)
                        {
                            StepCell cell = flow.Cells[index][step];
                            added[StepColumns[step]] = cell.Text;
                            added[StepColumns[step] + ToneSuffix] = cell.Tone;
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

        internal static List<GridRowBand> Bands(IList<DataRow> shown, IEnumerable<DataRow> all, DateTime asOf, out int lots)
        {
            lots = 0;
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
                lots += lot.LotId.Length > 0 ? 1 : 0;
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
                bool added = whole.IsAdded(flow);
                band.Tag(flow.SerialNo, flow.Scrapped ? SemanticKind.Success : added ? SemanticKind.Warning : SemanticKind.Neutral);
            }

            if (lot.Requests.Count > BandSerialLimit)
            {
                band.Tag("+" + Number(lot.Requests.Count - BandSerialLimit), SemanticKind.Neutral);
            }

            int lamellas = 0;
            List<DataRow> rows = new List<DataRow>();
            List<GridBandMark> marks = new List<GridBandMark>();

            foreach (RequestFlow flow in lot.Requests)
            {
                lamellas += flow.Rows.Count;
                rows.AddRange(flow.Rows);

                for (int index = 0; index < flow.Rows.Count; index++)
                {
                    marks.Add(MarkOf(flow.Rows[index], flow.Cells[index]));
                }
            }

            FailCount[] fails = FailsOf(rows);
            band.Strong(Number(lot.Requests.Count)).Text(lot.Requests.Count == 1 ? " request · " : " requests · ");
            band.Strong(Number(fails[0].Total)).Text(fails[0].Total == 1 ? " chip · " : " chips · ");
            band.Strong(Number(lamellas)).Text(lamellas == 1 ? " lamella" : " lamellas");
            string[] names = { " chip fail", " lamella fail", " analysis fail" };

            for (int index = 0; index < fails.Length; index++)
            {
                if (fails[index].Failed > 0)
                {
                    band.Text(Separator).Text(Number(fails[index].Failed) + names[index], SemanticKind.Error);
                }
            }

            bool anyNow = false;

            foreach (RequestFlow flow in lot.Requests)
            {
                StepCell longest = null;
                string longestStep = string.Empty;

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

                if (longest != null)
                {
                    band.Text(anyNow ? " / " : Separator + "now ");
                    band.Text((longestStep + " " + longest.Span).Trim(), longest.Over ? SemanticKind.Warning : SemanticKind.Info);
                    anyNow = true;
                }
            }

            band.Spacer().Marks(marks.ToArray());

            if (whole.Done)
            {
                DateTime? last = null;

                foreach (RequestFlow flow in whole.Requests)
                {
                    foreach (DataRow row in flow.Rows)
                    {
                        DateTime? scrap = TimeOf(row, Schemas.RequestReport.ScrapTm);

                        if (scrap.HasValue && (!last.HasValue || scrap.Value > last.Value))
                        {
                            last = scrap;
                        }
                    }
                }

                band.Note(MarkedDate(PassedMark + " Done", last));
                return band;
            }

            int scrapped = 0;

            foreach (RequestFlow flow in whole.Requests)
            {
                scrapped += flow.Scrapped ? 1 : 0;
            }

            band.Note("Scrap " + Number(scrapped) + "/" + Number(whole.Requests.Count));
            return band;
        }

        internal static GridBandMark MarkOf(DataRow row, StepCell[] cells)
        {
            if (TimeOf(row, Schemas.RequestReport.ScrapTm).HasValue)
            {
                return GridBandMark.Scrapped;
            }

            foreach (StepCell cell in cells)
            {
                if (cell.Tone == GridTones.Fail)
                {
                    return GridBandMark.Failed;
                }
            }

            foreach (StepCell cell in cells)
            {
                if (cell.Tone == GridTones.Over)
                {
                    return GridBandMark.Over;
                }

                if (cell.Tone == GridTones.Run)
                {
                    return cell.Running ? GridBandMark.Running : GridBandMark.Waiting;
                }

                if (cell.Tone == GridTones.None)
                {
                    return GridBandMark.NoResult;
                }
            }

            return Schemas.RequestReport.TemAnalysisRslt.Text(row).Length > 0 ? GridBandMark.Done : GridBandMark.NotStarted;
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
                        LogisticsCells(times, flow.Scrapped, rows.Exists(HasAnyStepWork), asOf, cells);
                    }

                    bool planned = times[CreatedDate].HasValue && (roundIndex == 0 || TimeOf(row, Schemas.RequestReport.ExchangePrepTm).HasValue);
                    ProcessCells(row, roundStart, planned, scrapped.HasValue, asOf, cells);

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
            if (jobFields == null)
            {
                RequestReportEntity entity = Schemas.RequestReport;
                jobFields = new[]
                {
                    new[] { entity.ExchangePrepTm, entity.ExchangeStartTm, entity.ExchangeEndTm },
                    new[] { entity.PrepPrepTm, entity.PrepStartTm, entity.PrepEndTm },
                    new[] { entity.FibPrepTm, entity.FibStartTm, entity.FibEndTm },
                    new[] { entity.TemPrepTm, entity.TemStartTm, entity.TemEndTm }
                };
            }

            return jobFields;
        }

        internal static Field[] Dates()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new[] { entity.ReqTm, entity.SendTm, entity.ArrivalTm, entity.RecptTm, entity.CreateTm };
        }

        internal static Field[] Judges()
        {
            if (judgeFields == null)
            {
                RequestReportEntity entity = Schemas.RequestReport;
                judgeFields = new Field[] { entity.PrepJudgeRslt, entity.FibJudgeRslt, entity.TemAnalysisRslt };
            }

            return judgeFields;
        }

        internal static DateTime? TimeOf(DataRow row, Field field)
        {
            return ReportTime.Read(row, field.Name);
        }

        internal static string UnreadTimes(IList<DataRow> rows)
        {
            List<Field> fields = new List<Field>(Dates());

            foreach (Field[] job in Jobs())
            {
                fields.AddRange(job);
            }

            fields.Add(Schemas.RequestReport.ScrapTm);
            List<string> unread = new List<string>();

            foreach (Field field in fields)
            {
                foreach (DataRow row in rows)
                {
                    if (ReportTime.IsUnread(row, field.Name))
                    {
                        unread.Add(field.Name + " = " + field.Text(row));
                        break;
                    }
                }
            }

            return string.Join(Environment.NewLine, unread.ToArray());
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
            List<DataRow> all = new List<DataRow>(rows);

            foreach (DataRow row in all)
            {
                fails[1].Add(row, entity.FibJudgeRslt);
                fails[2].Add(row, entity.TemAnalysisRslt);
            }

            foreach (List<DataRow> chip in ChipGroups(all))
            {
                if (IsChip(chip))
                {
                    fails[0].AddChip(chip, entity.PrepJudgeRslt);
                }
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

        private static void LogisticsCells(DateTime?[] times, bool scrapped, bool processed, DateTime asOf, StepCell[] cells)
        {
            int waitingAt = -1;
            DateTime? since = null;

            if (!times[CreatedDate].HasValue && !scrapped && !processed)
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
                else if (processed || HasLater(times, index))
                {
                    cells[index - 1] = new StepCell(SkippedMark, GridTones.Skip, -1d);
                }
            }
        }

        internal static bool HasPrepWork(DataRow row)
        {
            foreach (Field time in Jobs()[1])
            {
                if (TimeOf(row, time).HasValue)
                {
                    return true;
                }
            }

            return HasStepData(row, 1);
        }

        internal static bool HasStepData(DataRow row, int job)
        {
            Field judge = job == 0 ? null : Judges()[job - 1];
            return TimeOf(row, Jobs()[job][2]).HasValue || (judge != null && judge.Text(row).Length > 0);
        }

        internal static bool HasAnyStepWork(DataRow row)
        {
            for (int job = 0; job < Jobs().Length; job++)
            {
                if (HasStepData(row, job) || TimeOf(row, Jobs()[job][1]).HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        internal static List<List<DataRow>> ChipGroups(IEnumerable<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<DataRow> ordered = new List<DataRow>(rows);
            Dictionary<DataRow, int> given = new Dictionary<DataRow, int>();

            for (int index = 0; index < ordered.Count; index++)
            {
                given[ordered[index]] = index;
            }

            ordered.Sort(delegate (DataRow left, DataRow right)
            {
                int order = string.CompareOrdinal(entity.RemakeType.Text(left), entity.RemakeType.Text(right));
                order = order != 0 ? order : CompareSubs(left, right);
                return order != 0 ? order : given[left].CompareTo(given[right]);
            });
            Dictionary<string, List<string>> chipIds = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (DataRow row in ordered)
            {
                string chipId = entity.ChipWfId.Text(row);
                string scope = ChipScope(row);
                List<string> ids;

                if (chipId.Length == 0)
                {
                    continue;
                }

                if (!chipIds.TryGetValue(scope, out ids))
                {
                    ids = new List<string>();
                    chipIds.Add(scope, ids);
                }

                if (!ids.Contains(chipId))
                {
                    ids.Add(chipId);
                }
            }

            Dictionary<string, List<DataRow>> members = new Dictionary<string, List<DataRow>>(StringComparer.Ordinal);
            List<List<DataRow>> groups = new List<List<DataRow>>();

            foreach (DataRow row in ordered)
            {
                string scope = ChipScope(row);
                string chipId = entity.ChipWfId.Text(row);
                chipId = chipId.Length > 0 ? chipId : LinkedChip(entity.LamellaWfId.Text(row), chipIds, scope);
                string key = chipId.Length > 0
                        ? scope + "C\u001F" + chipId
                        : scope + "P\u001F" + entity.RemakeType.Text(row) + "\u001F" + entity.SampleNm.Text(row);
                List<DataRow> group;

                if (!members.TryGetValue(key, out group))
                {
                    group = new List<DataRow>();
                    members.Add(key, group);
                    groups.Add(group);
                }

                group.Add(row);
            }

            return groups;
        }

        internal static bool IsChip(List<DataRow> group)
        {
            return Schemas.RequestReport.WfId.Text(group[0]).Length > 0 || ChipIdOf(group).Length > 0;
        }

        internal static string ChipIdOf(List<DataRow> group)
        {
            Field chip = Schemas.RequestReport.ChipWfId;

            foreach (DataRow row in group)
            {
                if (chip.Text(row).Length > 0)
                {
                    return chip.Text(row);
                }
            }

            return string.Empty;
        }

        internal static DataRow StepRow(List<DataRow> rows, int job)
        {
            Field judge = job == 0 ? null : Judges()[job - 1];
            DataRow found = judge == null ? null : rows.Find(delegate (DataRow row) { return IsFail(row, judge); });
            found = found ?? rows.Find(delegate (DataRow row) { return HasStepData(row, job); });
            return found ?? rows.Find(delegate (DataRow row) { return TimeOf(row, Jobs()[job][1]).HasValue; });
        }

        private static string ChipScope(DataRow row)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return entity.ReqSerialNo.Text(row) + "\u001F" + entity.WfId.Text(row) + "\u001F";
        }

        private static string LinkedChip(string lamellaId, Dictionary<string, List<string>> chipIds, string scope)
        {
            List<string> ids;
            string linked = string.Empty;

            if (lamellaId.Length == 0 || !chipIds.TryGetValue(scope, out ids))
            {
                return linked;
            }

            foreach (string chipId in ids)
            {
                if (chipId.Length > linked.Length && lamellaId.StartsWith(chipId + "-", StringComparison.Ordinal))
                {
                    linked = chipId;
                }
            }

            return linked;
        }

        private static void ProcessCells(DataRow row, DateTime? roundStart, bool started, bool scrapped, DateTime asOf, StepCell[] cells)
        {
            Field[][] jobs = Jobs();
            Field[] judges = Judges();
            DateTime? previous = roundStart;
            int last = -1;
            bool open = true;

            for (int index = 0; index < jobs.Length; index++)
            {
                last = HasStepData(row, index) ? index : last;
            }

            int active = -1;

            for (int index = jobs.Length - 1; index > last && active < 0; index--)
            {
                active = TimeOf(row, jobs[index][1]).HasValue ? index : active;
            }

            for (int index = 0; index < jobs.Length; index++)
            {
                int step = ExchangeStep + index;
                DateTime? start = TimeOf(row, jobs[index][1]);
                DateTime? end = TimeOf(row, jobs[index][2]);
                Field judge = index == 0 ? null : judges[index - 1];
                bool judged = judge != null && judge.Text(row).Length > 0;

                if (end.HasValue || judged)
                {
                    if (judged && IsFail(row, judge))
                    {
                        cells[step] = new StepCell(MarkedDate(FailedMark, end), GridTones.Fail, -1d);
                        open = false;
                    }
                    else if (judge == null || judged)
                    {
                        cells[step] = Passed(end);
                        open = true;
                    }
                    else
                    {
                        cells[step] = new StepCell(TimeText(end), GridTones.None, -1d);
                        open = false;
                    }

                    previous = end;
                    continue;
                }

                if (index < last || index < active)
                {
                    cells[step] = new StepCell(SkippedMark, GridTones.Skip, -1d);
                    previous = null;
                    continue;
                }

                if (!scrapped && (index == active || (open && (last >= 0 || started))))
                {
                    cells[step] = Here(start.HasValue, previous.HasValue ? previous : start, asOf);
                }

                return;
            }
        }

        private static StepCell Passed(DateTime? time)
        {
            return new StepCell(MarkedDate(PassedMark, time), GridTones.Done, -1d);
        }

        private static StepCell Here(bool running, DateTime? since, DateTime asOf)
        {
            string mark = running ? RunningMark : WaitingMark;

            if (!since.HasValue)
            {
                return new StepCell(mark, GridTones.Run, 0d, running, string.Empty);
            }

            double minutes = Math.Max(0d, (asOf - since.Value).TotalMinutes);
            string span = SpanText(TimeSpan.FromMinutes(minutes));
            return new StepCell(mark + " " + span, minutes > OverMinutes ? GridTones.Over : GridTones.Run, minutes, running, span);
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

            internal StepCell(string text, string tone, double minutes)
                : this(text, tone, minutes, false, string.Empty)
            {
            }

            internal StepCell(string text, string tone, double minutes, bool running, string span)
            {
                this.Text = text;
                this.Tone = tone;
                this.Minutes = minutes;
                this.Running = running;
                this.Span = span;
            }

            internal string Text { get; private set; }

            internal string Tone { get; private set; }

            internal double Minutes { get; private set; }

            internal bool Running { get; private set; }

            internal string Span { get; private set; }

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
            internal int Total { get; private set; }

            internal int Decided { get; private set; }

            internal int Failed { get; private set; }

            internal void Add(DataRow row, Field judge)
            {
                this.Total++;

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

                this.Total++;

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

            internal bool IsAdded(RequestFlow flow)
            {
                return this.LotId.Length > 0 && !string.Equals(this.FirstSerial, flow.SerialNo, StringComparison.Ordinal);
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
