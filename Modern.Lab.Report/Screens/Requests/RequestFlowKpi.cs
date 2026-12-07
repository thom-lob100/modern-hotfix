using System;
using System.Collections.Generic;
using System.Data;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowKpi
    {
        internal const int ExchangeStep = 5;
        internal const int PrepStep = 6;
        internal const int FibStep = 7;
        internal const int TemStep = 8;
        internal const int ScrapStep = 9;

        internal static readonly string[] Captions =
        {
            "Request", "Sent", "Arrived", "Accept", "Created", "Exchange", "Prep AH", "FIB AH", "TEM AH", "Scrap"
        };

        private readonly int[] reached = new int[Captions.Length];
        private readonly bool[] here = new bool[Captions.Length];
        private readonly int[] failed = new int[3];
        private readonly int[] requestsReached = new int[Captions.Length];
        private readonly int[] requestsHere = new int[Captions.Length];
        private readonly int[] requestsOver = new int[Captions.Length];
        private readonly int[] requestsFailed = new int[3];

        private RequestFlowKpi()
        {
        }

        internal int Requests { get; private set; }

        internal static RequestFlowKpi Of(IList<DataRow> rows, DateTime asOf)
        {
            RequestFlowKpi kpi = new RequestFlowKpi();
            kpi.Count(rows ?? new List<DataRow>(), asOf);
            return kpi;
        }

        internal int Reached(int step)
        {
            return this.reached[step];
        }

        internal bool Here(int step)
        {
            return this.here[step];
        }

        internal int Failed(int step)
        {
            return step >= PrepStep && step <= TemStep ? this.failed[step - PrepStep] : 0;
        }

        internal int RequestsReached(int step)
        {
            return this.requestsReached[step];
        }

        internal int RequestsHere(int step)
        {
            return this.requestsHere[step];
        }

        internal int RequestsOver(int step)
        {
            return this.requestsOver[step];
        }

        internal int RequestsFailed(int step)
        {
            return step >= PrepStep && step <= TemStep ? this.requestsFailed[step - PrepStep] : 0;
        }

        private void Count(IList<DataRow> rows, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            Field[] dates = RequestFlowRows.Dates();
            Field[][] jobs = RequestFlowRows.Jobs();
            HashSet<string> wafers = new HashSet<string>(StringComparer.Ordinal);
            int chips = 0;

            foreach (RequestFlowRows.RequestFlow flow in RequestFlowRows.Flows(rows, asOf))
            {
                this.MarkCurrent(flow);

                if (flow.SerialNo.Trim().Length > 0)
                {
                    this.Requests++;
                    this.CountRequest(flow, dates, jobs);
                }
            }

            foreach (DataRow row in rows)
            {
                string wafer = RequestFlowRows.WaferKey(row);

                if (wafer.Length > 0 && entity.ExchangeEndTm.Text(row).Length > 0)
                {
                    wafers.Add(wafer);
                }

                if (entity.FibEndTm.Text(row).Length > 0)
                {
                    this.reached[FibStep]++;
                }

                if (entity.TemEndTm.Text(row).Length > 0)
                {
                    this.reached[TemStep]++;
                }
            }

            foreach (List<DataRow> chip in RequestFlowRows.ChipGroups(rows))
            {
                if (RequestFlowRows.IsChip(chip) && chip.Exists(delegate (DataRow row) { return entity.PrepEndTm.Text(row).Length > 0; }))
                {
                    chips++;
                }
            }

            this.reached[ExchangeStep] = wafers.Count;
            this.reached[PrepStep] = chips;
            RequestFlowRows.FailCount[] fails = RequestFlowRows.FailsOf(rows);

            for (int index = 0; index < fails.Length; index++)
            {
                this.failed[index] = fails[index].Failed;
            }
        }

        private void CountRequest(RequestFlowRows.RequestFlow flow, Field[] dates, Field[][] jobs)
        {
            List<DataRow> rows = new List<DataRow>(flow.Rows);

            for (int index = 0; index < dates.Length; index++)
            {
                if (RequestFlowRows.FirstTime(rows, dates[index]).HasValue)
                {
                    this.reached[index]++;
                    this.requestsReached[index]++;
                }
            }

            for (int index = 0; index < jobs.Length; index++)
            {
                if (RequestFlowRows.FirstTime(rows, jobs[index][2]).HasValue)
                {
                    this.requestsReached[ExchangeStep + index]++;
                }
            }

            if (flow.Scrapped)
            {
                this.reached[ScrapStep]++;
                this.requestsReached[ScrapStep]++;
            }

            Field[] judges = RequestFlowRows.Judges();

            for (int index = 0; index < judges.Length; index++)
            {
                if (!RequestFlowRows.FirstTime(rows, jobs[index + 1][2]).HasValue)
                {
                    continue;
                }

                foreach (DataRow row in rows)
                {
                    if (RequestFlowRows.IsFail(row, judges[index]))
                    {
                        this.requestsFailed[index]++;
                        break;
                    }
                }
            }

            bool[] at = new bool[Captions.Length];
            bool[] over = new bool[Captions.Length];

            foreach (RequestFlowRows.StepCell[] line in flow.Cells)
            {
                for (int step = 0; step < line.Length; step++)
                {
                    at[step + 1] = at[step + 1] || line[step].Minutes >= 0d;
                    over[step + 1] = over[step + 1] || line[step].Over;
                }
            }

            for (int step = 0; step < Captions.Length; step++)
            {
                if (at[step])
                {
                    this.requestsHere[step]++;
                }

                if (over[step])
                {
                    this.requestsOver[step]++;
                }
            }
        }

        private void MarkCurrent(RequestFlowRows.RequestFlow flow)
        {
            foreach (RequestFlowRows.StepCell[] line in flow.Cells)
            {
                for (int step = 0; step < line.Length; step++)
                {
                    if (line[step].Minutes >= 0d)
                    {
                        this.here[step + 1] = true;
                    }
                }
            }
        }
    }
}
