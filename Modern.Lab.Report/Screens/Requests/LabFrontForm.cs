using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;

namespace Modern.Lab.Report
{
    public partial class LabFrontForm : ReportFormBase
    {
        private LabFrontHeader header;
        private LabFrontFooter footer;
        private Label updated;
        private const int UpdatedWidth = 150;
        private DateTime asOf = DateTime.Now;

        public LabFrontForm()
        {
            this.InitializeComponent();
            this.InitializeReport();

            if (this.ReportGrid == null)
            {
                return;
            }

            this.ReportGrid.AllowSorting = false;
            this.ReportGrid.AutoFitColumns = false;
            this.ReportGrid.Look = GridLook.List;
            this.ReportGrid.ShowStatusBar = false;
            this.ReportGrid.RowDoubleClick += this.OnRowDoubleClick;
            this.header = new LabFrontHeader();
            this.ShowHeader(this.header, LabFrontHeader.PanelHeight);
            this.footer = new LabFrontFooter();
            this.ShowFooter(this.footer, LabFrontFooter.PanelHeight);
            this.updated = new Label();
            this.updated.AutoSize = false;
            this.updated.TextAlign = ContentAlignment.BottomRight;
            this.updated.Font = RequestFlowPaint.Text13;
            this.updated.ForeColor = RequestFlowPaint.Token("Brush.Trail.Updated");
            this.ShowTitleNote(this.updated, UpdatedWidth);
        }

        protected override void PrepareRows(DataTable rows)
        {
            this.asOf = DateTime.Now;
        }

        protected override DataTable ListRows(DataTable received)
        {
            return LabFrontRows.BuildList(received, this.asOf);
        }

        protected override void OnRowsShown(IList<DataRow> rows)
        {
            if (this.header == null)
            {
                return;
            }

            if (this.ReportData == null)
            {
                this.header.Clear();
                this.footer.Clear();
                this.updated.Text = string.Empty;
                return;
            }

            List<DataRow> counted = LabFrontRows.Counted(rows);
            LabFrontRows.Totals totals = LabFrontRows.Summarize(counted, this.asOf);
            this.header.Show(RequestFlowKpi.Of(counted, this.asOf), totals);
            this.footer.Show(totals);
            this.updated.Text = "Updated " + RequestFlowRows.TimeText(this.asOf);
        }

        private void OnRowDoubleClick(object sender, EventArgs e)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;

            if (selected == null || this.ReportData == null)
            {
                return;
            }

            LabFrontDetailDialogForm.ShowFor(this, this.ReportData, RequestFlowRows.SerialKey(selected.Row), this.asOf);
        }
    }
}
