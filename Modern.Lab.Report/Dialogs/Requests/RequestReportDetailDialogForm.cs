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

namespace Modern.Lab.Report
{
    public partial class RequestReportDetailDialogForm : ModernFormBase
    {
        private const string StepKeyColumn = "DETAIL_STEP_KEY";
        private const string StepColumn = "DETAIL_STEP";
        private const string PrepColumn = "DETAIL_PREP";
        private const string StartColumn = "DETAIL_START";
        private const string EndColumn = "DETAIL_END";
        private const string TargetColumn = "DETAIL_TARGET";
        private const string LotColumn = "DETAIL_LOT";
        private const string IdColumn = "DETAIL_ID";
        private const string JudgeColumn = "DETAIL_JUDGE";
        private const string JudgeToneColumn = "DETAIL_JUDGE_TONE";
        private const string MadeGroup = "Chip / Lamella";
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

            RequestReportEntity entity = Schemas.RequestReport;
            entity.Fields(this.rows[0])
                    .Only(
                            entity.ReqSerialNo.Name,
                            entity.LotId.Name,
                            entity.ReqTm.Name,
                            entity.SendTm.Name,
                            entity.DurableId.Name,
                            entity.ArrivalTm.Name,
                            entity.RecptTm.Name,
                            entity.CreateTm.Name)
                    .Apply(this.fieldRequest);
            this.fieldRequest.SetRow(this.rows[0]);
            this.gridSteps.DataSource = this.StepTable();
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
