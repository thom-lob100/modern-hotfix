using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;

namespace Modern.Lab.Report
{
    public partial class RequestFlowForm : ReportFormBase
    {
        private RequestFlowHeader header;
        private RequestFlowFooter footer;
        private Label updated;
        private const int UpdatedWidth = 150;
        private DateTime asOf = DateTime.Now;

        public RequestFlowForm()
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
            this.ReportGrid.RowBandMembers = RequestFlowRows.LotKeyColumn;
            this.ReportGrid.RowDoubleClick += this.OnRowDoubleClick;
            this.header = new RequestFlowHeader();
            this.ShowHeader(this.header, RequestFlowHeader.PanelHeight);
            this.footer = new RequestFlowFooter();
            this.ShowFooter(this.footer, RequestFlowFooter.PanelHeight);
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
            return RequestFlowRows.BuildList(received, this.asOf);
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
                this.ReportGrid.RowBands = null;
                return;
            }

            List<DataRow> all = RequestFlowRows.LiveRows(this.ReportData.Rows);
            RequestFlowKpi kpi = RequestFlowKpi.Of(rows, this.asOf);
            this.header.Show(kpi);
            int lots;
            List<GridRowBand> bands = RequestFlowRows.Bands(rows, all, this.asOf, out lots);
            this.footer.Show(kpi, rows.Count, lots);
            this.updated.Text = "Updated " + RequestFlowRows.TimeText(this.asOf);
            this.ReportGrid.RowBands = bands;
        }

        private void OnRowDoubleClick(object sender, EventArgs e)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;

            if (selected == null || this.ReportData == null)
            {
                return;
            }

            RequestFlowBranchDialogForm.ShowFor(this, this.ReportData, RequestFlowRows.SerialKey(selected.Row), this.asOf);
        }
    }
}
