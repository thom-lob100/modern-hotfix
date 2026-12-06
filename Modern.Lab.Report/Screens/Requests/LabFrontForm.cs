using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Report.Services;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    public partial class LabFrontForm : ReportFormBase
    {
        private LabFrontHeader header;
        private LabFrontFooter footer;
        private Label updated;
        private ContextMenuStrip rowMenu;
        private ToolStripMenuItem menuRequestDetail;
        private ToolStripMenuItem menuLotHistory;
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
            this.BuildRowMenu();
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

        private void BuildRowMenu()
        {
            this.components = new Container();
            this.rowMenu = new ContextMenuStrip(this.components);
            this.rowMenu.Renderer = new ModernMenuRenderer();
            this.menuRequestDetail = new ToolStripMenuItem("Request Detail");
            this.menuRequestDetail.Click += this.OnRowDoubleClick;
            this.menuLotHistory = new ToolStripMenuItem("Lot History");
            this.menuLotHistory.Click += this.OnLotHistoryClick;
            this.rowMenu.Items.Add(this.menuRequestDetail);
            this.rowMenu.Items.Add(this.menuLotHistory);
            this.rowMenu.Opening += this.OnRowMenuOpening;
            this.ReportGrid.ContextMenuStrip = this.rowMenu;
        }

        private void OnRowMenuOpening(object sender, CancelEventArgs e)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;
            bool chosen = selected != null && this.ReportData != null;
            this.menuRequestDetail.Enabled = chosen;
            this.menuLotHistory.Visible = ReportLinks.LotHistory != null;
            this.menuLotHistory.Enabled = chosen && Schemas.RequestReport.LotId.Text(selected.Row).Length > 0;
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

        private void OnLotHistoryClick(object sender, EventArgs e)
        {
            Action<IWin32Window, string> open = ReportLinks.LotHistory;
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;

            if (open == null || selected == null)
            {
                return;
            }

            string lotId = Schemas.RequestReport.LotId.Text(selected.Row);

            if (lotId.Length > 0)
            {
                open(this, lotId);
            }
        }
    }
}
