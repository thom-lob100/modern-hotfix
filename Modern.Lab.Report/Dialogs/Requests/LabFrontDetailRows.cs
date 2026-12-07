using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal static class LabFrontDetailRows
    {
        internal const string RoundToneColumn = "DETAIL_ROUND_TONE";
        internal const string WaferColumn = "DETAIL_WAFER";
        internal const string ChipColumn = "DETAIL_CHIP";
        internal const string LamellaColumn = "DETAIL_LAMELLA";
        internal const string IdToneSuffix = "_TONE";
        internal const string SubToneColumn = "DETAIL_SUB_TONE";
        internal const string FullTimeFormat = "yyyy-MM-dd HH:mm";
        internal const string NoValue = "—";
        internal const int JobCount = 4;
        internal const int FirstJobStep = 4;
        internal const int ScrapStep = 8;

        internal static readonly string[] StepColumns =
        {
            "DETAIL_EXCHANGE", "DETAIL_PREP_AH", "DETAIL_FIB_AH", "DETAIL_TEM_AH", "DETAIL_SCRAP"
        };

        internal static ModernDataGridColumn[] ListDefinitions()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<ModernDataGridColumn> columns = new List<ModernDataGridColumn>();
            ModernDataGridColumn sub = Tone(entity.ReqSubSerialNo.Name, "SubSerial No", SubToneColumn);
            sub.LeftLine = false;
            columns.Add(sub);
            ModernDataGridColumn round = Tone(entity.RemakeType.Name, "Round", RoundToneColumn);
            round.BadgeWidthValues = RequestFlowRows.RoundWidthValues;
            columns.Add(round);
            columns.Add(Tone(WaferColumn, "Wafer Id", WaferColumn + IdToneSuffix));
            columns.Add(Tone(entity.SampleNm.Name, "Sample", string.Empty));
            columns.Add(Tone(ChipColumn, "Chip Id", ChipColumn + IdToneSuffix));
            columns.Add(Tone(LamellaColumn, "Lamella Id", LamellaColumn + IdToneSuffix));

            for (int index = 0; index < StepColumns.Length; index++)
            {
                ModernDataGridColumn step = Tone(
                        StepColumns[index], RequestFlowRows.StepCaptions[FirstJobStep + index], StepColumns[index] + IdToneSuffix);
                step.BadgeWidthValues = RequestFlowRows.StepWidthValues;
                columns.Add(step);
            }

            return columns.ToArray();
        }

        internal static DataTable BuildList(RequestFlowRows.RequestFlow flow)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataTable list = new DataTable("LabFrontDetailList");
            list.Locale = CultureInfo.InvariantCulture;

            foreach (string name in new[]
            {
                entity.ReqSubSerialNo.Name, SubToneColumn, entity.RemakeType.Name, RoundToneColumn, WaferColumn, WaferColumn + IdToneSuffix,
                entity.SampleNm.Name, ChipColumn, ChipColumn + IdToneSuffix, LamellaColumn, LamellaColumn + IdToneSuffix
            })
            {
                list.Columns.Add(name, typeof(string));
            }

            foreach (string name in StepColumns)
            {
                list.Columns.Add(name, typeof(string));
                list.Columns.Add(name + IdToneSuffix, typeof(string));
            }

            for (int line = 0; line < flow.Rows.Count; line++)
            {
                DataRow source = flow.Rows[line];
                DataRow added = list.NewRow();
                string round = entity.RemakeType.Text(source);
                added[entity.ReqSubSerialNo.Name] = entity.ReqSubSerialNo.Text(source);
                added[SubToneColumn] = GridTones.Strong;
                added[entity.RemakeType.Name] = round;
                added[RoundToneColumn] = round.Length > 0 ? RequestFlowRows.RoundTone(round) : string.Empty;
                SetId(added, WaferColumn, entity.WfId.Text(source));
                added[entity.SampleNm.Name] = entity.SampleNm.Text(source);
                SetId(added, ChipColumn, entity.ChipWfId.Text(source));
                SetId(added, LamellaColumn, entity.LamellaWfId.Text(source));

                for (int index = 0; index < StepColumns.Length; index++)
                {
                    RequestFlowRows.StepCell cell = flow.Cells[line][FirstJobStep + index];
                    added[StepColumns[index]] = cell.Text;
                    added[StepColumns[index] + IdToneSuffix] = cell.Tone;
                }

                list.Rows.Add(added);
            }

            list.AcceptChanges();
            return list;
        }

        internal static Detail DetailOf(RequestFlowRows.RequestFlow flow, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            Detail detail = new Detail();
            detail.SerialNo = flow.SerialNo.Trim();
            detail.Scrapped = flow.Scrapped;
            detail.LotId = FirstText(flow.Rows, entity.LotId);
            detail.RequestDate = FullTime(RequestFlowRows.FirstTime(flow.Rows, entity.ReqTm));
            detail.SentAt = FullTime(RequestFlowRows.FirstTime(flow.Rows, entity.SendTm));
            detail.FoupId = FirstText(flow.Rows, entity.DurableId);
            detail.Arrived = FullTime(RequestFlowRows.FirstTime(flow.Rows, entity.ArrivalTm));
            detail.AcceptDate = FullTime(RequestFlowRows.FirstTime(flow.Rows, entity.RecptTm));
            detail.CreateTime = FullTime(RequestFlowRows.FirstTime(flow.Rows, entity.CreateTm));

            foreach (KeyValuePair<string, List<DataRow>> round in RequestFlowRows.Rounds(flow.Rows))
            {
                if (round.Key.Trim().Length > 0)
                {
                    detail.Rounds.Add(round.Key.Trim());
                }
            }

            detail.Wafers = Distinct(flow.Rows, entity.WfId);
            detail.Chips = Distinct(flow.Rows, entity.ChipWfId);
            detail.Lamellas = CountWith(flow.Rows, entity.ReqSubSerialNo);
            RequestFlowRows.FailCount[] fails = RequestFlowRows.FailsOf(flow.Rows);
            detail.ChipFails = fails[0].Failed;
            detail.LamellaFails = fails[1].Failed;
            detail.AnalysisFails = fails[2].Failed;
            detail.ScrapDone = CountTimes(flow.Rows, entity.ScrapTm);
            detail.ScrapAll = flow.Rows.Count;
            bool staying = false;

            for (int step = 0; step < RequestFlowRows.StepCaptions.Length; step++)
            {
                RequestFlowRows.StepCell longest = null;

                foreach (RequestFlowRows.StepCell[] line in flow.Cells)
                {
                    if (line[step].Minutes >= 0d && (longest == null || line[step].Minutes > longest.Minutes))
                    {
                        longest = line[step];
                    }
                }

                if (longest != null)
                {
                    staying = true;
                    detail.Now.Add(new Stay(RequestFlowRows.StepCaptions[step], longest));
                }
            }

            detail.Now.Sort(delegate (Stay left, Stay right) { return right.Cell.Minutes.CompareTo(left.Cell.Minutes); });
            detail.TotalTime = TotalOf(flow, staying, asOf);
            Field[][] jobs = RequestFlowRows.Jobs();

            for (int job = 0; job < JobCount; job++)
            {
                detail.JobTimes[job] = JobTimeOf(flow, job, jobs[job][1], jobs[job][2], asOf);
            }

            return detail;
        }

        internal static LinkIds LinkIdsOf(RequestFlowRows.RequestFlow flow, int index)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            LinkIds ids = new LinkIds();

            foreach (DataRow member in flow.Rows)
            {
                string foupId = entity.DurableId.Text(member).Trim();

                if (foupId.Length > 0)
                {
                    ids.FoupId = foupId;
                    break;
                }
            }

            if (index >= 0 && index < flow.Rows.Count)
            {
                DataRow row = flow.Rows[index];
                ids.TargetFoupId = entity.ExchangeTgtDurableId.Text(row).Trim();
                ids.TargetTrayId = entity.PrepTgtDurableId.Text(row).Trim();
                ids.ChipLotId = entity.ChipLotId.Text(row).Trim();
                ids.LamellaLotId = entity.LamellaLotId.Text(row).Trim();
            }

            return ids;
        }

        internal static Line LineOf(RequestFlowRows.RequestFlow flow, int index, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataRow row = flow.Rows[index];
            Line line = new Line();
            line.SubNo = entity.ReqSubSerialNo.Text(row);
            line.Round = entity.RemakeType.Text(row);
            line.WaferId = Shown(entity.WfId.Text(row));
            line.Sample = Shown(entity.SampleNm.Text(row));
            line.Recipe = Shown(entity.RecipeNm.Text(row));
            Field[][] jobs = RequestFlowRows.Jobs();

            for (int job = 0; job < JobCount; job++)
            {
                DateTime? start = RequestFlowRows.TimeOf(row, jobs[job][1]);
                DateTime? end = RequestFlowRows.TimeOf(row, jobs[job][2]);
                Job item = new Job();
                item.Prep = ShortTime(RequestFlowRows.TimeOf(row, jobs[job][0]));
                item.Start = ShortTime(start);
                item.End = ShortTime(end);
                item.Cell = flow.Cells[index][FirstJobStep + job];
                item.ProcessTime = Between(start, end, IsRunning(item.Cell), asOf);
                line.Jobs[job] = item;
            }

            line.TargetFoupId = Shown(entity.ExchangeTgtDurableId.Text(row));
            line.TargetTrayId = Shown(entity.PrepTgtDurableId.Text(row));
            line.ChipLotId = Shown(entity.ChipLotId.Text(row));
            line.ChipId = Shown(entity.ChipWfId.Text(row));
            line.ChipJudge = entity.PrepJudgeRslt.Text(row);
            line.LamellaLotId = Shown(entity.LamellaLotId.Text(row));
            line.LamellaId = Shown(entity.LamellaWfId.Text(row));
            line.LamellaJudge = entity.FibJudgeRslt.Text(row);
            line.Result = entity.TemAnalysisRslt.Text(row);
            line.Scrap = ShortTime(RequestFlowRows.TimeOf(row, entity.ScrapTm));
            return line;
        }

        private static Lapse TotalOf(RequestFlowRows.RequestFlow flow, bool staying, DateTime asOf)
        {
            DateTime? requested = RequestFlowRows.FirstTime(flow.Rows, Schemas.RequestReport.ReqTm);

            if (!requested.HasValue)
            {
                return Lapse.None;
            }

            if (staying)
            {
                return new Lapse(Span(asOf - requested.Value), true);
            }

            DateTime? last = null;

            foreach (Field[] job in RequestFlowRows.Jobs())
            {
                foreach (DataRow row in flow.Rows)
                {
                    DateTime? end = RequestFlowRows.TimeOf(row, job[2]);

                    if (end.HasValue && (!last.HasValue || end.Value > last.Value))
                    {
                        last = end;
                    }
                }
            }

            return last.HasValue ? new Lapse(Span(last.Value - requested.Value), false) : Lapse.None;
        }

        private static Lapse JobTimeOf(RequestFlowRows.RequestFlow flow, int job, Field startField, Field endField, DateTime asOf)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            TimeSpan total = TimeSpan.Zero;
            bool running = false;
            bool any = false;

            for (int line = 0; line < flow.Rows.Count; line++)
            {
                DateTime? start = RequestFlowRows.TimeOf(flow.Rows[line], startField);
                DateTime? end = RequestFlowRows.TimeOf(flow.Rows[line], endField);

                if (!start.HasValue || (!end.HasValue && !IsRunning(flow.Cells[line][FirstJobStep + job])))
                {
                    continue;
                }

                string key = start.Value.Ticks.ToString(CultureInfo.InvariantCulture) + "|"
                        + (end.HasValue ? end.Value.Ticks.ToString(CultureInfo.InvariantCulture) : string.Empty);

                if (!seen.Add(key))
                {
                    continue;
                }

                TimeSpan taken = (end.HasValue ? end.Value : asOf) - start.Value;
                total += taken > TimeSpan.Zero ? taken : TimeSpan.Zero;
                running = running || !end.HasValue;
                any = true;
            }

            return any ? new Lapse(Span(total), running) : Lapse.None;
        }

        private static Lapse Between(DateTime? start, DateTime? end, bool running, DateTime asOf)
        {
            if (!start.HasValue || (!end.HasValue && !running))
            {
                return Lapse.None;
            }

            return new Lapse(Span((end.HasValue ? end.Value : asOf) - start.Value), !end.HasValue);
        }

        private static bool IsRunning(RequestFlowRows.StepCell cell)
        {
            return cell.Minutes >= 0d && cell.Running;
        }

        private static string Span(TimeSpan span)
        {
            return RequestFlowRows.SpanText(span > TimeSpan.Zero ? span : TimeSpan.Zero);
        }

        private static string FullTime(DateTime? time)
        {
            return time.HasValue ? time.Value.ToString(FullTimeFormat, CultureInfo.InvariantCulture) : NoValue;
        }

        private static string ShortTime(DateTime? time)
        {
            return time.HasValue ? RequestFlowRows.TimeText(time) : NoValue;
        }

        private static string Shown(string value)
        {
            return string.IsNullOrEmpty(value) ? NoValue : value;
        }

        private static string FirstText(IEnumerable<DataRow> rows, Field field)
        {
            foreach (DataRow row in rows)
            {
                string value = field.Text(row);

                if (value.Length > 0)
                {
                    return value;
                }
            }

            return NoValue;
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

        private static int CountWith(IEnumerable<DataRow> rows, Field field)
        {
            int count = 0;

            foreach (DataRow row in rows)
            {
                count += field.Text(row).Length > 0 ? 1 : 0;
            }

            return count;
        }

        private static int CountTimes(IEnumerable<DataRow> rows, Field field)
        {
            int count = 0;

            foreach (DataRow row in rows)
            {
                count += RequestFlowRows.TimeOf(row, field).HasValue ? 1 : 0;
            }

            return count;
        }

        private static void SetId(DataRow row, string column, string value)
        {
            row[column] = value.Length > 0 ? value : NoValue;
            row[column + IdToneSuffix] = value.Length > 0 ? string.Empty : GridTones.Skip;
        }

        private static ModernDataGridColumn Tone(string name, string caption, string toneMember)
        {
            ModernDataGridColumn column = new ModernDataGridColumn(name, caption);
            column.Kind = GridColumnKind.Tone;
            column.ToneMember = toneMember;
            column.AllowFilter = false;
            column.LeftLine = true;
            column.TextAlignment = GridTextAlignment.Center;
            column.HeaderAlignment = GridTextAlignment.Center;
            return column;
        }

        internal sealed class Lapse
        {
            internal static readonly Lapse None = new Lapse(string.Empty, false);

            internal Lapse(string text, bool running)
            {
                this.Text = text;
                this.Running = running;
            }

            internal string Text { get; private set; }

            internal bool Running { get; private set; }

            internal bool HasValue
            {
                get { return this.Text.Length > 0; }
            }
        }

        internal sealed class Stay
        {
            internal Stay(string step, RequestFlowRows.StepCell cell)
            {
                this.Step = step;
                this.Cell = cell;
            }

            internal string Step { get; private set; }

            internal RequestFlowRows.StepCell Cell { get; private set; }
        }

        internal sealed class Detail
        {
            private readonly List<string> rounds = new List<string>();
            private readonly List<Stay> now = new List<Stay>();
            private readonly Lapse[] jobTimes = { Lapse.None, Lapse.None, Lapse.None, Lapse.None };

            internal string SerialNo { get; set; }

            internal bool Scrapped { get; set; }

            internal string LotId { get; set; }

            internal string RequestDate { get; set; }

            internal string SentAt { get; set; }

            internal string FoupId { get; set; }

            internal string Arrived { get; set; }

            internal string AcceptDate { get; set; }

            internal string CreateTime { get; set; }

            internal int Wafers { get; set; }

            internal int Chips { get; set; }

            internal int Lamellas { get; set; }

            internal int ChipFails { get; set; }

            internal int LamellaFails { get; set; }

            internal int AnalysisFails { get; set; }

            internal int ScrapDone { get; set; }

            internal int ScrapAll { get; set; }

            internal Lapse TotalTime { get; set; }

            internal List<string> Rounds
            {
                get { return this.rounds; }
            }

            internal List<Stay> Now
            {
                get { return this.now; }
            }

            internal Lapse[] JobTimes
            {
                get { return this.jobTimes; }
            }
        }

        internal sealed class Job
        {
            internal string Prep { get; set; }

            internal string Start { get; set; }

            internal string End { get; set; }

            internal Lapse ProcessTime { get; set; }

            internal RequestFlowRows.StepCell Cell { get; set; }
        }

        internal sealed class LinkIds
        {
            internal LinkIds()
            {
                this.FoupId = string.Empty;
                this.TargetFoupId = string.Empty;
                this.TargetTrayId = string.Empty;
                this.ChipLotId = string.Empty;
                this.LamellaLotId = string.Empty;
            }

            internal string FoupId { get; set; }

            internal string TargetFoupId { get; set; }

            internal string TargetTrayId { get; set; }

            internal string ChipLotId { get; set; }

            internal string LamellaLotId { get; set; }
        }

        internal sealed class Line
        {
            private readonly Job[] jobs = new Job[JobCount];

            internal string SubNo { get; set; }

            internal string Round { get; set; }

            internal string WaferId { get; set; }

            internal string Sample { get; set; }

            internal string Recipe { get; set; }

            internal string TargetFoupId { get; set; }

            internal string TargetTrayId { get; set; }

            internal string ChipLotId { get; set; }

            internal string ChipId { get; set; }

            internal string ChipJudge { get; set; }

            internal string LamellaLotId { get; set; }

            internal string LamellaId { get; set; }

            internal string LamellaJudge { get; set; }

            internal string Result { get; set; }

            internal string Scrap { get; set; }

            internal Job[] Jobs
            {
                get { return this.jobs; }
            }
        }
    }
}
