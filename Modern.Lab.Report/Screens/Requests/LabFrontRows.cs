using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal static class LabFrontRows
    {
        internal const string SerialToneColumn = "FRONT_SERIAL_TONE";
        internal const string SerialTagColumn = "FRONT_SERIAL_TAG";
        internal const string LotColumn = "FRONT_LOT";
        internal const string LotToneColumn = "FRONT_LOT_TONE";
        internal const string RequestColumn = "FRONT_REQUEST";
        internal const string RoundColumn = "FRONT_ROUND";
        internal const string RoundToneColumn = "FRONT_ROUND_TONE";
        internal const string WaferColumn = "FRONT_W";
        internal const string ChipColumn = "FRONT_C";
        internal const string LamellaColumn = "FRONT_L";
        internal const string TextToneColumn = "FRONT_TEXT_TONE";
        internal const string ToneSuffix = "_TONE";
        internal const string FailSuffix = "_FAIL";
        internal const double SerialWidth = 116d;
        internal const double LotWidth = 104d;
        internal const double RequestWidth = 92d;
        internal const double RoundWidth = 58d;
        internal const double CountWidth = 34d;
        internal const double StepWidth = 116d;
        internal const double JudgedStepWidth = 167d;

        private const int LogisticsSteps = 4;
        private const int ExchangeStep = 4;
        private const int PrepStep = 5;
        private const int TemStep = 7;
        private const int ScrapStep = 8;

        internal static readonly string[] StepColumns =
        {
            "FRONT_SENT", "FRONT_ARRIVED", "FRONT_ACCEPT", "FRONT_CREATED", "FRONT_EXCHANGE", "FRONT_PREP_AH", "FRONT_FIB_AH", "FRONT_TEM_AH", "FRONT_SCRAP"
        };

        internal static ModernDataGridColumn[] ListDefinitions()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<ModernDataGridColumn> columns = new List<ModernDataGridColumn>();

            ModernDataGridColumn serial = Tone(entity.ReqSerialNo.Name, "Serial No", SerialWidth, SerialToneColumn);
            serial.ToneTagMember = SerialTagColumn;
            serial.AllowFilter = true;
            serial.LeftLine = false;
            columns.Add(serial);
            columns.Add(Tone(LotColumn, "Lot Id", LotWidth, LotToneColumn));
            columns.Add(Tone(RequestColumn, "Request", RequestWidth, TextToneColumn));
            ModernDataGridColumn round = Tone(RoundColumn, "Round", RoundWidth, RoundToneColumn);
            round.BadgeWidthValues = RequestFlowRows.RoundWidthValues;
            columns.Add(round);
            columns.Add(Count(WaferColumn, "W"));
            columns.Add(Count(ChipColumn, "C"));
            columns.Add(Count(LamellaColumn, "L"));

            for (int index = 0; index < StepColumns.Length; index++)
            {
                bool judged = index >= PrepStep && index <= TemStep;
                ModernDataGridColumn step = Tone(
                        StepColumns[index], RequestFlowRows.StepCaptions[index], judged ? JudgedStepWidth : StepWidth, StepColumns[index] + ToneSuffix);
                step.BadgeWidthValues = RequestFlowRows.StepWidthValues;

                if (judged)
                {
                    step.ToneTagMember = StepColumns[index] + FailSuffix;
                    step.ToneTagTone = GridTones.Fail;
                }

                columns.Add(step);
            }

            return columns.ToArray();
        }

        internal static DataTable BuildList(DataTable received, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataTable list = new DataTable("LabFrontList");
            list.Locale = CultureInfo.InvariantCulture;
            list.Columns.Add(entity.ReqSerialNo.Name, typeof(string));
            list.Columns.Add(entity.LotId.Name, typeof(string));

            foreach (string name in new[]
            {
                SerialToneColumn, SerialTagColumn, LotColumn, LotToneColumn, RequestColumn, RoundColumn, RoundToneColumn,
                WaferColumn, ChipColumn, LamellaColumn, TextToneColumn
            })
            {
                list.Columns.Add(name, typeof(string));
            }

            for (int index = 0; index < StepColumns.Length; index++)
            {
                list.Columns.Add(StepColumns[index], typeof(string));
                list.Columns.Add(StepColumns[index] + ToneSuffix, typeof(string));

                if (index >= PrepStep && index <= TemStep)
                {
                    list.Columns.Add(StepColumns[index] + FailSuffix, typeof(string));
                }
            }

            List<DataRow> live = RequestFlowRows.LiveRows(received.Rows);
            HashSet<string> added = AddedSerials(Counted(live), asOf);

            foreach (RequestFlowRows.RequestFlow flow in Requests(live, asOf))
            {
                list.Rows.Add(RowOf(list, flow, added.Contains(flow.SerialNo)));
            }

            list.AcceptChanges();
            return list;
        }

        internal static List<DataRow> Counted(IEnumerable<DataRow> rows)
        {
            List<DataRow> counted = new List<DataRow>();

            foreach (DataRow row in rows)
            {
                if (RequestFlowRows.SerialKey(row).Trim().Length > 0)
                {
                    counted.Add(row);
                }
            }

            return counted;
        }

        internal static Totals Summarize(IEnumerable<DataRow> rows, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            Totals totals = new Totals();
            HashSet<string> lots = new HashSet<string>(StringComparer.Ordinal);
            List<DataRow> counted = new List<DataRow>();

            foreach (RequestFlowRows.RequestFlow flow in Requests(rows, asOf))
            {
                string lotId = entity.LotId.Text(flow.Rows[0]);
                totals.Requests++;
                totals.Scrapped += flow.Scrapped ? 1 : 0;
                totals.Over += flow.Over ? 1 : 0;
                totals.Lamellas += Lamellas(flow.Rows).Count;
                counted.AddRange(flow.Rows);

                if (lotId.Length > 0)
                {
                    lots.Add(lotId);
                }
            }

            RequestFlowRows.FailCount[] fails = RequestFlowRows.FailsOf(counted);
            totals.Lots = lots.Count;
            totals.ChipFails = fails[0].Failed;
            totals.LamellaFails = fails[1].Failed;
            totals.AnalysisFails = fails[2].Failed;
            return totals;
        }

        private static List<RequestFlowRows.RequestFlow> Requests(IEnumerable<DataRow> rows, DateTime asOf)
        {
            List<RequestFlowRows.RequestFlow> requests = new List<RequestFlowRows.RequestFlow>();

            foreach (RequestFlowRows.RequestFlow flow in RequestFlowRows.Flows(rows, asOf))
            {
                if (flow.SerialNo.Trim().Length > 0)
                {
                    requests.Add(flow);
                }
            }

            requests.Sort(CompareRequests);
            return requests;
        }

        private static HashSet<string> AddedSerials(IEnumerable<DataRow> rows, DateTime asOf)
        {
            HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);

            foreach (RequestFlowRows.LotFlow lot in RequestFlowRows.Lots(rows, asOf))
            {
                foreach (RequestFlowRows.RequestFlow flow in lot.Requests)
                {
                    if (lot.IsAdded(flow))
                    {
                        added.Add(flow.SerialNo);
                    }
                }
            }

            return added;
        }

        private static int CompareRequests(RequestFlowRows.RequestFlow left, RequestFlowRows.RequestFlow right)
        {
            if (left.Scrapped != right.Scrapped)
            {
                return left.Scrapped ? 1 : -1;
            }

            if (left.Scrapped)
            {
                DateTime? a = LastTime(left.Rows, Schemas.RequestReport.ScrapTm);
                DateTime? b = LastTime(right.Rows, Schemas.RequestReport.ScrapTm);
                int done = Nullable.Compare(b, a);
                return done != 0 ? done : string.CompareOrdinal(left.SerialNo, right.SerialNo);
            }

            int order = right.LongestMinutes.CompareTo(left.LongestMinutes);

            if (order != 0)
            {
                return order;
            }

            DateTime? first = RequestFlowRows.FirstTime(left.Rows, Schemas.RequestReport.ReqTm);
            DateTime? second = RequestFlowRows.FirstTime(right.Rows, Schemas.RequestReport.ReqTm);
            int requested = first.HasValue && second.HasValue ? first.Value.CompareTo(second.Value) : first.HasValue ? -1 : second.HasValue ? 1 : 0;
            return requested != 0 ? requested : string.CompareOrdinal(left.SerialNo, right.SerialNo);
        }

        private static DataRow RowOf(DataTable list, RequestFlowRows.RequestFlow flow, bool added)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataRow row = list.NewRow();
            string dimmed = flow.Scrapped ? GridTones.Skip : string.Empty;
            string lotId = entity.LotId.Text(flow.Rows[0]);
            string round = LatestRound(flow.Rows);

            row[entity.ReqSerialNo.Name] = flow.SerialNo;
            row[entity.LotId.Name] = lotId;
            row[SerialToneColumn] = flow.Scrapped ? GridTones.Skip : GridTones.Strong;
            row[SerialTagColumn] = added ? RequestFlowRows.AddedText : string.Empty;
            row[LotColumn] = lotId.Length > 0 ? lotId : RequestFlowRows.SkippedMark;
            row[LotToneColumn] = lotId.Length > 0 ? dimmed : GridTones.Skip;
            row[RequestColumn] = RequestFlowRows.TimeText(RequestFlowRows.FirstTime(flow.Rows, entity.ReqTm));
            row[RoundColumn] = round;
            row[RoundToneColumn] = flow.Scrapped ? GridTones.Skip : round.Length > 0 ? RequestFlowRows.RoundTone(round) : string.Empty;
            row[WaferColumn] = Number(Distinct(flow.Rows, entity.WfId));
            row[ChipColumn] = Number(Distinct(flow.Rows, entity.ChipWfId));
            row[LamellaColumn] = Number(Lamellas(flow.Rows).Count);
            row[TextToneColumn] = dimmed;

            for (int step = 0; step < LogisticsSteps; step++)
            {
                RequestFlowRows.StepCell cell = flow.Cells[0][step];
                row[StepColumns[step]] = cell.Text;
                row[StepColumns[step] + ToneSuffix] = Dim(cell.Tone, flow.Scrapped);
            }

            RequestFlowRows.FailCount[] fails = RequestFlowRows.FailsOf(flow.Rows);
            Field[][] jobs = RequestFlowRows.Jobs();

            for (int step = ExchangeStep; step <= TemStep; step++)
            {
                StepText body = ProcessText(flow, step, jobs[step - ExchangeStep][2]);
                row[StepColumns[step]] = body.Text;
                row[StepColumns[step] + ToneSuffix] = Dim(body.Tone, flow.Scrapped);

                if (step >= PrepStep)
                {
                    int failed = fails[step - PrepStep].Failed;
                    row[StepColumns[step] + FailSuffix] = failed > 0 ? RequestFlowRows.FailedMark + " " + Number(failed) : string.Empty;
                }
            }

            StepText scrap = ScrapText(flow);
            row[StepColumns[ScrapStep]] = scrap.Text;
            row[StepColumns[ScrapStep] + ToneSuffix] = scrap.Tone;
            return row;
        }

        private static StepText ProcessText(RequestFlowRows.RequestFlow flow, int step, Field end)
        {
            RequestFlowRows.StepCell longest = null;
            bool noResult = false;
            bool passed = false;
            bool failed = false;
            DateTime? passedAt = null;
            DateTime? failedAt = null;

            for (int line = 0; line < flow.Rows.Count; line++)
            {
                RequestFlowRows.StepCell cell = flow.Cells[line][step];

                if (cell.Minutes >= 0d)
                {
                    longest = longest == null || cell.Minutes > longest.Minutes ? cell : longest;
                }
                else if (cell.Tone == GridTones.None)
                {
                    noResult = true;
                }
                else if (cell.Tone == GridTones.Done)
                {
                    passed = true;
                    passedAt = Later(passedAt, RequestFlowRows.TimeOf(flow.Rows[line], end));
                }
                else if (cell.Tone == GridTones.Fail)
                {
                    failed = true;
                    failedAt = Later(failedAt, RequestFlowRows.TimeOf(flow.Rows[line], end));
                }
            }

            if (longest != null)
            {
                return new StepText(longest.Text, longest.Tone);
            }

            if (noResult)
            {
                return new StepText(RequestFlowRows.NoResultText, GridTones.None);
            }

            if (passed)
            {
                return new StepText(Marked(RequestFlowRows.PassedMark, passedAt), GridTones.Done);
            }

            return failed ? new StepText(Marked(RequestFlowRows.FailedMark, failedAt), GridTones.Fail) : new StepText(string.Empty, string.Empty);
        }

        private static StepText ScrapText(RequestFlowRows.RequestFlow flow)
        {
            int scrapped = 0;

            foreach (DataRow row in flow.Rows)
            {
                scrapped += RequestFlowRows.TimeOf(row, Schemas.RequestReport.ScrapTm).HasValue ? 1 : 0;
            }

            if (flow.Scrapped)
            {
                return new StepText(Marked(RequestFlowRows.PassedMark, LastTime(flow.Rows, Schemas.RequestReport.ScrapTm)), GridTones.Skip);
            }

            return scrapped > 0
                    ? new StepText(Number(scrapped) + "/" + Number(flow.Rows.Count), string.Empty)
                    : new StepText(string.Empty, string.Empty);
        }

        private static string Dim(string tone, bool scrapped)
        {
            return scrapped && (tone == GridTones.Done || string.IsNullOrEmpty(tone)) ? GridTones.Skip : tone;
        }

        private static string Marked(string mark, DateTime? time)
        {
            return time.HasValue ? mark + " " + RequestFlowRows.TimeText(time) : mark;
        }

        private static DateTime? Later(DateTime? current, DateTime? candidate)
        {
            return candidate.HasValue && (!current.HasValue || candidate.Value > current.Value) ? candidate : current;
        }

        private static DateTime? LastTime(IEnumerable<DataRow> rows, Field field)
        {
            DateTime? last = null;

            foreach (DataRow row in rows)
            {
                last = Later(last, RequestFlowRows.TimeOf(row, field));
            }

            return last;
        }

        private static string LatestRound(IEnumerable<DataRow> rows)
        {
            List<KeyValuePair<string, List<DataRow>>> rounds = RequestFlowRows.Rounds(rows);
            return rounds.Count > 0 ? rounds[rounds.Count - 1].Key.Trim() : string.Empty;
        }

        private static int Distinct(IEnumerable<DataRow> rows, Field field)
        {
            HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);

            foreach (DataRow row in rows)
            {
                string value = field.Text(row);

                if (value.Length > 0)
                {
                    values.Add(value);
                }
            }

            return values.Count;
        }

        private static List<DataRow> Lamellas(IEnumerable<DataRow> rows)
        {
            List<DataRow> lamellas = new List<DataRow>();

            foreach (DataRow row in rows)
            {
                if (Schemas.RequestReport.ReqSubSerialNo.Text(row).Length > 0)
                {
                    lamellas.Add(row);
                }
            }

            return lamellas;
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static ModernDataGridColumn Tone(string name, string caption, double width, string toneMember)
        {
            ModernDataGridColumn column = new ModernDataGridColumn(name, caption);
            column.Kind = GridColumnKind.Tone;
            column.ToneMember = toneMember;
            column.Width = width;
            column.FillWidth = true;
            column.AllowFilter = false;
            column.LeftLine = true;
            column.TextAlignment = GridTextAlignment.Left;
            return column;
        }

        private static ModernDataGridColumn Count(string name, string caption)
        {
            ModernDataGridColumn column = Tone(name, caption, CountWidth, TextToneColumn);
            column.TextAlignment = GridTextAlignment.Center;
            column.HeaderAlignment = GridTextAlignment.Center;
            return column;
        }

        internal sealed class Totals
        {
            internal int Requests { get; set; }

            internal int Scrapped { get; set; }

            internal int Lots { get; set; }

            internal int Over { get; set; }

            internal int Lamellas { get; set; }

            internal int ChipFails { get; set; }

            internal int LamellaFails { get; set; }

            internal int AnalysisFails { get; set; }

            internal int Open
            {
                get { return this.Requests - this.Scrapped; }
            }

            internal int Fails
            {
                get { return this.ChipFails + this.LamellaFails + this.AnalysisFails; }
            }
        }

        private sealed class StepText
        {
            internal StepText(string text, string tone)
            {
                this.Text = text;
                this.Tone = tone;
            }

            internal string Text { get; private set; }

            internal string Tone { get; private set; }
        }
    }
}
