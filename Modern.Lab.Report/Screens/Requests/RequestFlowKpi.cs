using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowKpi
    {
        private readonly int[] now = new int[RequestFlowRows.StageCount];
        private readonly int[] done = new int[RequestFlowRows.StageCount];
        private readonly List<double>[] spans = new List<double>[RequestFlowRows.StageCount];
        private readonly int[] decided = new int[3];
        private readonly int[] failed = new int[3];
        private readonly List<double> leads = new List<double>();

        private RequestFlowKpi()
        {
            for (int index = 0; index < this.spans.Length; index++)
            {
                this.spans[index] = new List<double>();
            }
        }

        internal int Received { get; private set; }

        internal int Open { get; private set; }

        internal int DoneRequests { get; private set; }

        internal int WithFail { get; private set; }

        internal int Reversed { get; private set; }

        internal int LeadCount
        {
            get { return this.leads.Count; }
        }

        internal static RequestFlowKpi Of(IList<DataRow> rows)
        {
            RequestFlowKpi kpi = new RequestFlowKpi();
            kpi.Count(rows ?? new List<DataRow>());
            return kpi;
        }

        internal int NowAt(int stage)
        {
            return this.now[stage];
        }

        internal int DoneAt(int stage)
        {
            return this.done[stage];
        }

        internal string MedianAt(int stage)
        {
            return Median(this.spans[stage]);
        }

        internal string LeadMedian()
        {
            return Median(this.leads);
        }

        internal int Failed(int index)
        {
            return this.failed[index];
        }

        internal string Rate(int index)
        {
            return this.decided[index] > 0
                    ? Math.Round((this.decided[index] - this.failed[index]) * 100d / this.decided[index], MidpointRounding.AwayFromZero)
                            .ToString("0", CultureInfo.InvariantCulture) + "%"
                    : "–";
        }

        private void Count(IList<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            Field[] dates = RequestFlowRows.Dates();
            Field[][] jobs = RequestFlowRows.Jobs();

            foreach (KeyValuePair<string, List<DataRow>> request in RequestFlowRows.GroupBy(rows, entity.ReqSerialNo))
            {
                this.Received++;
                bool isDone = RequestFlowRows.IsDone(request.Value);
                DateTime?[] times = new DateTime?[dates.Length];

                for (int index = 0; index < dates.Length; index++)
                {
                    times[index] = RequestFlowRows.FirstTime(request.Value, dates[index]);
                }

                if (isDone)
                {
                    this.DoneRequests++;
                    DateTime? end = RequestFlowRows.LatestOf(request.Value, entity.TemEndTm);

                    if (times[0].HasValue && end.HasValue && end.Value >= times[0].Value)
                    {
                        this.leads.Add((end.Value - times[0].Value).TotalMinutes);
                    }
                }
                else
                {
                    this.Open++;
                }

                foreach (RequestFlowRows.Position position in RequestFlowRows.Positions(request.Value))
                {
                    if (position.Stage >= 0)
                    {
                        this.now[position.Stage]++;
                    }
                }

                for (int index = 0; index < dates.Length; index++)
                {
                    this.Step(index, index > 0 ? times[index - 1] : null, times[index]);
                }

                List<KeyValuePair<string, List<DataRow>>> rounds = RequestFlowRows.Rounds(request.Value);

                for (int roundIndex = 0; roundIndex < rounds.Count; roundIndex++)
                {
                    DateTime? previous = roundIndex == 0 ? times[dates.Length - 1] : RequestFlowRows.RoundStart(rounds[roundIndex].Value);

                    for (int index = 0; index < jobs.Length; index++)
                    {
                        DateTime? ended = RequestFlowRows.LatestOf(rounds[roundIndex].Value, jobs[index][2]);
                        this.Step(RequestFlowRows.ExchangeStage + index, previous, ended);
                        previous = ended;
                    }
                }

                RequestFlowRows.FailCount[] fails = RequestFlowRows.FailsOf(request.Value);
                bool anyFail = false;

                for (int index = 0; index < fails.Length; index++)
                {
                    this.decided[index] += fails[index].Decided;
                    this.failed[index] += fails[index].Failed;
                    anyFail = anyFail || fails[index].Failed > 0;
                }

                if (!isDone && anyFail)
                {
                    this.WithFail++;
                }
            }
        }

        private void Step(int stage, DateTime? previous, DateTime? reached)
        {
            if (!reached.HasValue)
            {
                return;
            }

            this.done[stage]++;

            if (!previous.HasValue)
            {
                return;
            }

            if (reached.Value < previous.Value)
            {
                this.Reversed++;
                return;
            }

            this.spans[stage].Add((reached.Value - previous.Value).TotalMinutes);
        }

        private static string Median(List<double> values)
        {
            if (values.Count == 0)
            {
                return "–";
            }

            List<double> sorted = new List<double>(values);
            sorted.Sort();
            int middle = sorted.Count / 2;
            double median = sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2d;
            return RequestFlowRows.SpanText(TimeSpan.FromMinutes(median));
        }
    }
}
