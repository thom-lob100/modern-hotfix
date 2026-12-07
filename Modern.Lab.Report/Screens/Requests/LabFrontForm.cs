using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Messaging;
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
        private ToolStripMenuItem menuLotManagement;
        private ToolStripMenuItem menuLotHistory;
        private ToolStripMenuItem menuLotEquipment;
        private ToolStripMenuItem menuRequestFlow;
        private ToolStripMenuItem menuRequestReport;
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
            this.ReportGrid.AutoFitColumns = true;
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
            this.NoteUnreadTimes(rows);
        }

        private void NoteUnreadTimes(DataTable rows)
        {
            string unread = rows == null ? string.Empty : RequestFlowRows.UnreadTimes(RequestFlowRows.LiveRows(rows.Rows));

            if (unread.Length == 0 || !this.IsHandleCreated)
            {
                return;
            }

            this.BeginInvoke(new MethodInvoker(delegate
            {
                if (!this.IsDisposed && !this.Disposing && object.ReferenceEquals(this.ReportData, rows))
                {
                    this.ShowErrorMessage(
                            this.QueryFailedCaption, RequestFlowRows.UnreadTimesWhy, RequestFlowRows.UnreadTimesNext, unread);
                }
            }));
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
            this.menuLotManagement = new ToolStripMenuItem("Lot Management");
            this.menuLotManagement.Click += this.OnLotManagementClick;
            this.menuLotHistory = new ToolStripMenuItem("Lot History");
            this.menuLotHistory.Click += this.OnLotHistoryClick;
            this.menuLotEquipment = new ToolStripMenuItem("Lot / Equipment");
            this.menuLotEquipment.Click += this.OnLotEquipmentClick;
            this.menuRequestFlow = new ToolStripMenuItem("Request Flow");
            this.menuRequestFlow.Click += this.OnRequestFlowClick;
            this.menuRequestReport = new ToolStripMenuItem("Request Report");
            this.menuRequestReport.Click += this.OnRequestReportClick;
            this.rowMenu.Items.Add(this.menuRequestDetail);
            this.rowMenu.Items.Add(this.menuLotManagement);
            this.rowMenu.Items.Add(this.menuLotHistory);
            this.rowMenu.Items.Add(this.menuLotEquipment);
            this.rowMenu.Items.Add(this.menuRequestFlow);
            this.rowMenu.Items.Add(this.menuRequestReport);
            this.rowMenu.Opening += this.OnRowMenuOpening;
            this.ReportGrid.ContextMenuStrip = this.rowMenu;
        }

        private void OnRowMenuOpening(object sender, CancelEventArgs e)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;
            bool chosen = selected != null && this.ReportData != null;
            this.menuRequestDetail.Enabled = chosen;
            bool hasLot = chosen && Schemas.RequestReport.LotId.Text(selected.Row).Length > 0;
            this.menuLotManagement.Visible = ReportLinks.LotManagement != null;
            this.menuLotManagement.Enabled = hasLot;
            this.menuLotHistory.Visible = ReportLinks.LotHistory != null;
            this.menuLotHistory.Enabled = hasLot;
            this.menuLotEquipment.Visible = ReportLinks.LotEquipment != null;
            this.menuLotEquipment.Enabled = hasLot;
            bool hasRequest = chosen && this.AppliedConditions != null
                    && RequestFlowRows.SerialKey(selected.Row).Trim().Length > 0;
            this.menuRequestFlow.Visible = ReportLinks.RequestFlow != null;
            this.menuRequestFlow.Enabled = hasRequest;
            this.menuRequestReport.Visible = ReportLinks.RequestReport != null;
            this.menuRequestReport.Enabled = hasRequest;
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

        private void OnLotManagementClick(object sender, EventArgs e)
        {
            this.OpenLotLink(ReportLinks.LotManagement);
        }

        private void OnLotHistoryClick(object sender, EventArgs e)
        {
            this.OpenLotLink(ReportLinks.LotHistory);
        }

        private void OnLotEquipmentClick(object sender, EventArgs e)
        {
            this.OpenLotLink(ReportLinks.LotEquipment);
        }

        private void OnRequestFlowClick(object sender, EventArgs e)
        {
            this.OpenRequestLink(ReportLinks.RequestFlow);
        }

        private void OnRequestReportClick(object sender, EventArgs e)
        {
            this.OpenRequestLink(ReportLinks.RequestReport);
        }

        private void OpenRequestLink(Action<IWin32Window, string, RequestParameters> open)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;
            RequestParameters conditions = this.AppliedConditions;

            if (open == null || selected == null || conditions == null)
            {
                return;
            }

            string reqSerialNo = RequestFlowRows.SerialKey(selected.Row);

            if (reqSerialNo.Trim().Length > 0)
            {
                open(this, reqSerialNo, conditions);
            }
        }

        private void OpenLotLink(Action<IWin32Window, string> open)
        {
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
