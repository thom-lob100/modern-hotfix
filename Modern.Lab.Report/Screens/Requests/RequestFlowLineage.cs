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
    internal static class RequestFlowLineage
    {
        internal static List<GridRowDetail> Of(DataTable received)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<GridRowDetail> details = new List<GridRowDetail>();
            List<DataRow> rows = new List<DataRow>();

            foreach (DataRow row in received.Rows)
            {
                if (row.RowState != DataRowState.Deleted)
                {
                    rows.Add(row);
                }
            }

            foreach (KeyValuePair<string, List<DataRow>> request in RequestFlowRows.GroupBy(rows, entity.ReqSerialNo))
            {
                details.Add(Build(request.Key, request.Value));
            }

            return details;
        }

        private static GridRowDetail Build(string serialNo, List<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            GridRowDetail detail = new GridRowDetail(serialNo);

            if (!RequestFlowRows.FirstTime(rows, entity.CreateTm).HasValue)
            {
                return detail.Header(new GridCellParts().Note("Not created yet — no wafer, chip or lamella to show."), null);
            }

            Tally tally = new Tally();
            List<Action<GridRowDetail>> groups = new List<Action<GridRowDetail>>();

            foreach (KeyValuePair<string, List<DataRow>> round in RequestFlowRows.Rounds(rows))
            {
                List<DataRow> members = round.Value;
                string name = round.Key;
                List<CardLine> cards = Cards(members, tally);
                groups.Add(delegate (GridRowDetail target)
                {
                    target.Group(new GridCellParts().Tag(name.Length > 0 ? name : "–", SemanticKind.Neutral).NewLine().Note(Period(members)));

                    foreach (CardLine card in cards)
                    {
                        target.Card(card.Column, card.Frame, card.Content);
                    }
                });
            }

            detail.Header(
                    new GridCellParts().Strong("Lineage"),
                    new GridCellParts()
                            .Mark(ModernStepState.Completed).Note("Pass")
                            .Mark(ModernStepState.Failed).Note("Fail")
                            .Mark(ModernStepState.Current).Note("Running")
                            .Mark(ModernStepState.Pending).Note("Waiting"));
            detail.Column(new GridCellParts().Strong("Round"));
            detail.Column(ColumnHeader("Wafer", "Exchange", tally.Wafers, "wafers", 0));
            detail.Column(ColumnHeader("Chip", "Prep AH", tally.Chips, "chips", tally.ChipFails));
            detail.Column(ColumnHeader("Lamella", "FIB AH", tally.Lamellas, "lamellas", tally.LamellaFails));
            detail.Column(ColumnHeader("Analysis", "TEM", tally.Analyses, "analyses", tally.AnalysisFails));

            foreach (Action<GridRowDetail> group in groups)
            {
                group(detail);
            }

            return detail;
        }

        private static List<CardLine> Cards(List<DataRow> rows, Tally tally)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<CardLine> cards = new List<CardLine>();

            foreach (KeyValuePair<string, List<DataRow>> wafer in RequestFlowRows.GroupBy(rows, entity.WfId))
            {
                Outcome exchange = JobOutcome(wafer.Value, RequestFlowRows.Jobs()[0], null);
                tally.Wafers++;
                cards.Add(new CardLine(1, exchange.Frame, Card(IdParts(wafer.Key, "No Wafer Id"), exchange)));

                if (!exchange.Passed)
                {
                    continue;
                }

                foreach (KeyValuePair<string, List<DataRow>> chip in RequestFlowRows.GroupBy(wafer.Value, entity.SampleNm))
                {
                    Outcome prep = JobOutcome(chip.Value, RequestFlowRows.Jobs()[1], entity.PrepJudgeRslt);
                    tally.Chips++;
                    tally.ChipFails += prep.Failed ? 1 : 0;
                    GridCellParts chipId = IdParts(ChipId(chip.Value), "No Chip Id");

                    if (chip.Key.Length > 0)
                    {
                        chipId.Tag(chip.Key, SemanticKind.Neutral);
                    }

                    cards.Add(new CardLine(2, prep.Frame, Card(chipId, prep)));

                    if (!prep.Passed)
                    {
                        continue;
                    }

                    foreach (DataRow row in chip.Value)
                    {
                        List<DataRow> one = new List<DataRow> { row };
                        Outcome fib = JobOutcome(one, RequestFlowRows.Jobs()[2], entity.FibJudgeRslt);
                        tally.Lamellas++;
                        tally.LamellaFails += fib.Failed ? 1 : 0;
                        GridCellParts lamellaId = IdParts(entity.LamellaWfId.Text(row), "No Lamella Id").Note("Sub " + entity.ReqSubSerialNo.Text(row));
                        cards.Add(new CardLine(3, fib.Frame, Card(lamellaId, fib)));

                        if (!fib.Passed)
                        {
                            continue;
                        }

                        Outcome tem = JobOutcome(one, RequestFlowRows.Jobs()[3], entity.TemAnalysisRslt);
                        tally.Analyses++;
                        tally.AnalysisFails += tem.Failed ? 1 : 0;
                        cards.Add(new CardLine(4, tem.Frame, Card(new GridCellParts().Note("Sub " + entity.ReqSubSerialNo.Text(row)), tem)));
                    }
                }
            }

            return cards;
        }

        private static Outcome JobOutcome(List<DataRow> rows, Field[] job, Field judge)
        {
            DateTime? started = RequestFlowRows.FirstTime(rows, job[1]);
            DateTime? ended = RequestFlowRows.LatestOf(rows, job[2]);

            if (judge == null)
            {
                return ended.HasValue
                        ? new Outcome(ModernStepState.Completed, null, "Exchange done", SemanticKind.None, ended, true, false)
                        : started.HasValue
                                ? new Outcome(ModernStepState.Current, ModernStepState.Current, "Running", SemanticKind.None, started, false, false)
                                : new Outcome(ModernStepState.Pending, ModernStepState.Pending, "Waiting", SemanticKind.None, null, false, false);
            }

            bool anyFail = false;
            bool anyJudge = false;

            foreach (DataRow row in rows)
            {
                anyJudge = anyJudge || judge.Text(row).Length > 0;
                anyFail = anyFail || RequestFlowRows.IsFail(row, judge);
            }

            if (anyFail)
            {
                return new Outcome(ModernStepState.Failed, ModernStepState.Failed, "Fail", SemanticKind.Error, ended, false, true);
            }

            if (anyJudge)
            {
                return new Outcome(ModernStepState.Completed, ModernStepState.Completed, "Pass", SemanticKind.None, ended, true, false);
            }

            if (ended.HasValue)
            {
                return new Outcome(ModernStepState.Completed, null, "No result", SemanticKind.Warning, ended, false, false);
            }

            return started.HasValue
                    ? new Outcome(ModernStepState.Current, ModernStepState.Current, "Running", SemanticKind.None, started, false, false)
                    : new Outcome(ModernStepState.Pending, ModernStepState.Pending, "Waiting", SemanticKind.None, null, false, false);
        }

        private static GridCellParts Card(GridCellParts id, Outcome outcome)
        {
            GridCellParts parts = id.NewLine();

            if (outcome.Mark.HasValue)
            {
                parts.Mark(outcome.Mark.Value);
            }

            parts.Text(outcome.Text, outcome.Semantic);

            if (outcome.Time.HasValue)
            {
                parts.NewLine().Note((outcome.Frame == ModernStepState.Current ? "started " : string.Empty) + RequestFlowRows.TimeText(outcome.Time));
            }

            return parts;
        }

        private static GridCellParts IdParts(string id, string missing)
        {
            return id.Length > 0 ? new GridCellParts().Strong(id) : new GridCellParts().Note(missing);
        }

        private static string ChipId(List<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;

            foreach (DataRow row in rows)
            {
                string id = entity.ChipWfId.Text(row);

                if (id.Length > 0)
                {
                    return id;
                }
            }

            return string.Empty;
        }

        private static GridCellParts ColumnHeader(string name, string step, int count, string noun, int fails)
        {
            GridCellParts parts = new GridCellParts().Strong(name).Note(step).NewLine().Note(count.ToString("N0", CultureInfo.InvariantCulture) + " " + noun);
            return fails > 0 ? parts.Text(fails.ToString("N0", CultureInfo.InvariantCulture) + " fail", SemanticKind.Error) : parts;
        }

        private static string Period(List<DataRow> rows)
        {
            DateTime? start = RequestFlowRows.RoundStart(rows);

            if (!start.HasValue)
            {
                return "not started";
            }

            bool open = false;

            foreach (DataRow row in rows)
            {
                open = open || RequestFlowRows.IsOpen(row);
            }

            DateTime? end = RequestFlowRows.LatestEnd(rows);
            return RequestFlowRows.TimeText(start) + " → " + (open || !end.HasValue ? "now" : RequestFlowRows.TimeText(end));
        }

        private sealed class Tally
        {
            internal int Wafers { get; set; }

            internal int Chips { get; set; }

            internal int ChipFails { get; set; }

            internal int Lamellas { get; set; }

            internal int LamellaFails { get; set; }

            internal int Analyses { get; set; }

            internal int AnalysisFails { get; set; }
        }

        private sealed class CardLine
        {
            internal CardLine(int column, ModernStepState frame, GridCellParts content)
            {
                this.Column = column;
                this.Frame = frame;
                this.Content = content;
            }

            internal int Column { get; private set; }

            internal ModernStepState Frame { get; private set; }

            internal GridCellParts Content { get; private set; }
        }

        private sealed class Outcome
        {
            internal Outcome(ModernStepState frame, ModernStepState? mark, string text, SemanticKind semantic, DateTime? time, bool passed, bool failed)
            {
                this.Frame = frame;
                this.Mark = mark;
                this.Text = text;
                this.Semantic = semantic;
                this.Time = time;
                this.Passed = passed;
                this.Failed = failed;
            }

            internal ModernStepState Frame { get; private set; }

            internal ModernStepState? Mark { get; private set; }

            internal string Text { get; private set; }

            internal SemanticKind Semantic { get; private set; }

            internal DateTime? Time { get; private set; }

            internal bool Passed { get; private set; }

            internal bool Failed { get; private set; }
        }
    }
}
