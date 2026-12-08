using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Captions;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Display;

namespace Modern.Lab.Report
{
    public partial class RequestReportDetailDialogForm : ModernFormBase
    {
        private const string StepKeyColumn = "DETAIL_STEP_KEY";
        private const string StepColumn = "DETAIL_STEP";
        private const string PrepColumn = "DETAIL_PREP";
        private const string StartColumn = "DETAIL_START";
        private const string EndColumn = "DETAIL_END";
        private const string PrevToPrepColumn = "DETAIL_PREV_TO_PREP";
        private const string PrepToStartColumn = "DETAIL_PREP_TO_START";
        private const string StartToEndColumn = "DETAIL_START_TO_END";
        private const string TargetColumn = "DETAIL_TARGET";
        private const string LotColumn = "DETAIL_LOT";
        private const string IdColumn = "DETAIL_ID";
        private const string JudgeColumn = "DETAIL_JUDGE";
        private const string JudgeToneColumn = "DETAIL_JUDGE_TONE";
        private const string MadeGroup = "Chip / Lamella";
        private const string ElapsedGroup = "Elapsed";
        private const string LeadTimeMember = "DETAIL_LEAD_TIME";
        private const string StageGapMember = "DETAIL_STAGE_GAP_";
        private const string Arrow = " \u2192 ";
        private const int PrepCell = 0;
        private const int StartCell = 1;
        private const int EndCell = 2;
        private const int JudgeCell = 6;

        private static readonly string[] StepNames = { "Exchange", "Prep AH", "FIB AH", "TEM", "Scrap" };
        private static readonly string[] CellColumns = { PrepColumn, StartColumn, EndColumn, TargetColumn, LotColumn, IdColumn, JudgeColumn };

        private List<DataRow> rows = new List<DataRow>();

        public RequestReportDetailDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.gridSteps.AllowSorting = false;
            this.gridSteps.Look = GridLook.List;
        }

        internal static void ShowFor(IWin32Window owner, List<DataRow> requestRows)
        {
            if (requestRows == null || requestRows.Count == 0)
            {
                return;
            }

            using (RequestReportDetailDialogForm dialog = new RequestReportDetailDialogForm())
            {
                dialog.rows = requestRows;
                dialog.ShowDialog(owner);
            }
        }

        protected override void DeclareColumns()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            ModernDataGridColumn[] columns =
            {
                new ModernDataGridColumn(StepColumn, "Step"),
                new ModernDataGridColumn(entity.RemakeType.Name, "Remake Type"),
                new ModernDataGridColumn(PrepColumn, "Prep") { Format = AutoColumns.TimeFormat },
                new ModernDataGridColumn(StartColumn, "Start") { Format = AutoColumns.TimeFormat },
                new ModernDataGridColumn(EndColumn, "End") { Format = AutoColumns.TimeFormat },
                new ModernDataGridColumn(PrevToPrepColumn, "Prev" + Arrow + "Prep") { HeaderGroup = ElapsedGroup },
                new ModernDataGridColumn(PrepToStartColumn, "Prep" + Arrow + "Start") { HeaderGroup = ElapsedGroup },
                new ModernDataGridColumn(StartToEndColumn, "Start" + Arrow + "End") { HeaderGroup = ElapsedGroup },
                new ModernDataGridColumn(TargetColumn, "Target Id"),
                new ModernDataGridColumn(entity.ReqSubSerialNo.Name, "SubSerial No"),
                new ModernDataGridColumn(entity.WfId.Name, "Wafer Id"),
                new ModernDataGridColumn(entity.SampleNm.Name, "Sample"),
                new ModernDataGridColumn(LotColumn, "Lot Id") { HeaderGroup = MadeGroup },
                new ModernDataGridColumn(IdColumn, "Id") { HeaderGroup = MadeGroup },
                new ModernDataGridColumn(JudgeColumn, "Judge") { Kind = GridColumnKind.Tone, ToneMember = JudgeToneColumn }
            };

            for (int index = 0; index < columns.Length; index++)
            {
                columns[index].MergeCells = columns[index].Kind != GridColumnKind.Tone;
                columns[index].LeftLine = index > 0;
            }

            this.gridSteps.MergeKeyMember = StepKeyColumn;
            this.gridSteps.ConfigureColumns(columns);
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode || this.rows.Count == 0)
            {
                return;
            }

            this.ShowRequest();
            this.gridSteps.DataSource = this.StepTable();
        }

        private void ShowRequest()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            DataRow first = this.rows[0];
            Field[] dates = RequestFlowRows.Dates();
            List<ModernFieldDefinition> fields = new List<ModernFieldDefinition>(
                    entity.Fields().Only(entity.ReqSerialNo.Name, entity.LotId.Name, entity.DurableId.Name).ToArray());
            fields.Add(new ModernFieldDefinition("Lead Time", LeadTimeMember));

            for (int index = 0; index < dates.Length; index++)
            {
                foreach (ModernFieldDefinition date in entity.Fields().Only(dates[index].Name).ToArray())
                {
                    date.StartColumn = index + 1;
                    fields.Add(date);
                }
            }

            for (int index = 1; index < dates.Length; index++)
            {
                ModernFieldDefinition gap = new ModernFieldDefinition(
                        RequestFlowKpi.Captions[index - 1] + Arrow + RequestFlowKpi.Captions[index], StageGapMember + index.ToString(CultureInfo.InvariantCulture));
                gap.StartColumn = index + 1;
                fields.Add(gap);
            }

            this.fieldRequest.DefineFields(fields.ToArray());
            this.fieldRequest.SetRow(first);
            DateTime? requested = RequestFlowRows.TimeOf(first, dates[0]);
            DateTime? last = this.LastTime();
            bool later = requested.HasValue && last.HasValue && last.Value > requested.Value;
            this.fieldRequest.SetValue(LeadTimeMember, later ? Elapsed(requested, last) : string.Empty);

            for (int index = 1; index < dates.Length; index++)
            {
                this.fieldRequest.SetValue(
                        StageGapMember + index.ToString(CultureInfo.InvariantCulture),
                        Elapsed(RequestFlowRows.TimeOf(first, dates[index - 1]), RequestFlowRows.TimeOf(first, dates[index])));
            }
        }

        private DateTime? LastTime()
        {
            List<Field> later = new List<Field>(RequestFlowRows.Dates());
            later.RemoveAt(0);

            foreach (Field[] job in RequestFlowRows.Jobs())
            {
                later.AddRange(job);
            }

            later.Add(Schemas.RequestReport.ScrapTm);
            DateTime? last = null;

            foreach (DataRow row in this.rows)
            {
                foreach (Field field in later)
                {
                    DateTime? time = RequestFlowRows.TimeOf(row, field);

                    if (time.HasValue && (!last.HasValue || time.Value > last.Value))
                    {
                        last = time;
                    }
                }
            }

            return last;
        }

        private static string Elapsed(DateTime? from, DateTime? to)
        {
            if (!from.HasValue || !to.HasValue)
            {
                return string.Empty;
            }

            string text = RequestFlowRows.SpanText((to.Value - from.Value).Duration());
            return to.Value < from.Value ? "-" + text : text;
        }

        private static DateTime? StepTime(DataRow row, Field field)
        {
            return field == null ? (DateTime?)null : RequestFlowRows.TimeOf(row, field);
        }

        private static Field[][] StepFields()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            return new Field[][]
            {
                new Field[] { entity.ExchangePrepTm, entity.ExchangeStartTm, entity.ExchangeEndTm, entity.ExchangeTgtDurableId, null, null, null },
                new Field[] { entity.PrepPrepTm, entity.PrepStartTm, entity.PrepEndTm, entity.PrepTgtDurableId, entity.ChipLotId, entity.ChipWfId, entity.PrepJudgeRslt },
                new Field[] { entity.FibPrepTm, entity.FibStartTm, entity.FibEndTm, null, entity.LamellaLotId, entity.LamellaWfId, entity.FibJudgeRslt },
                new Field[] { entity.TemPrepTm, entity.TemStartTm, entity.TemEndTm, null, null, null, entity.TemAnalysisRslt },
                new Field[] { null, null, entity.ScrapTm, null, null, null, null }
            };
        }

        private DataTable StepTable()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            Field[] copied = { entity.RemakeType, entity.ReqSubSerialNo, entity.WfId, entity.SampleNm };
            Field[][] steps = StepFields();
            string screen = ModernLanguageApplier.ScreenOf(this);
            DataTable table = new DataTable("RequestReportDetail");
            table.Locale = CultureInfo.InvariantCulture;
            table.Columns.Add(StepKeyColumn, typeof(string));
            table.Columns.Add(StepColumn, typeof(string));
            table.Columns.Add(JudgeToneColumn, typeof(string));

            foreach (Field field in copied)
            {
                table.Columns.Add(field.Name, typeof(object));
            }

            foreach (string column in CellColumns)
            {
                table.Columns.Add(column, typeof(object));
            }

            table.Columns.Add(PrevToPrepColumn, typeof(string));
            table.Columns.Add(PrepToStartColumn, typeof(string));
            table.Columns.Add(StartToEndColumn, typeof(string));

            for (int step = 0; step < steps.Length; step++)
            {
                foreach (DataRow row in this.rows)
                {
                    DataRow added = table.NewRow();
                    bool any = false;

                    for (int cell = 0; cell < CellColumns.Length; cell++)
                    {
                        any = Copy(row, steps[step][cell], added, CellColumns[cell]) || any;
                    }

                    if (!any)
                    {
                        continue;
                    }

                    foreach (Field field in copied)
                    {
                        Copy(row, field, added, field.Name);
                    }

                    DateTime? previous = step == 0
                            ? RequestFlowRows.TimeOf(row, entity.CreateTm)
                            : StepTime(row, steps[step - 1][EndCell]);
                    DateTime? prep = StepTime(row, steps[step][PrepCell]);
                    DateTime? start = StepTime(row, steps[step][StartCell]);
                    added[PrevToPrepColumn] = Elapsed(previous, prep);
                    added[PrepToStartColumn] = Elapsed(prep, start);
                    added[StartToEndColumn] = Elapsed(start, StepTime(row, steps[step][EndCell]));

                    Field judge = steps[step][JudgeCell];
                    added[StepKeyColumn] = StepNames[step];
                    added[StepColumn] = ModernLanguage.Translate(screen, StepNames[step], StepColumn);
                    added[JudgeToneColumn] = judge != null && RequestFlowRows.IsFail(row, judge) ? GridTones.Fail : string.Empty;
                    table.Rows.Add(added);
                }
            }

            table.AcceptChanges();
            return table;
        }

        private static bool Copy(DataRow from, Field field, DataRow to, string column)
        {
            if (field == null || field.Text(from).Length == 0)
            {
                return false;
            }

            to[column] = from[field.Name];
            return true;
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
