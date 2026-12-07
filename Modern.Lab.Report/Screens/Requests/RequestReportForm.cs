using System;
using System.Collections.Generic;
using System.Data;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.Reporting;

namespace Modern.Lab.Report
{
    public partial class RequestReportForm : ReportFormBase
    {
        private RequestFlowHeader header;
        private DateTime asOf = DateTime.Now;

        public RequestReportForm()
        {
            this.InitializeComponent();
            this.InitializeReport();

            if (this.ReportGrid == null)
            {
                return;
            }

            this.ReportGrid.Look = GridLook.List;
            this.ReportGrid.RowDoubleClick += this.OnRowDoubleClick;
            this.header = new RequestFlowHeader();
            this.ShowHeader(this.header, RequestFlowHeader.PanelHeight);
        }

        public void OpenRequest(string reqSerialNo, RequestParameters conditions)
        {
            string serial = reqSerialNo ?? string.Empty;

            if (serial.Trim().Length == 0 || conditions == null)
            {
                return;
            }

            this.OpenLink(conditions, () => this.FocusRequest(serial), "Request " + serial + " was not found.");
        }

        private bool FocusRequest(string serial)
        {
            if (this.ReportGrid.SelectRow(item => IsRequest(item, serial)))
            {
                return true;
            }

            this.ReportGrid.SelectedIndex = -1;
            return false;
        }

        private static bool IsRequest(object item, string serial)
        {
            DataRowView view = item as DataRowView;

            return view != null
                    && string.Equals(RequestFlowRows.SerialKey(view.Row), serial, StringComparison.Ordinal);
        }

        protected override void PrepareRows(DataTable rows)
        {
            this.asOf = DateTime.Now;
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
                return;
            }

            this.header.Show(RequestFlowKpi.Of(this.RowsOfShownRequests(rows), this.asOf));
        }

        private void OnRowDoubleClick(object sender, EventArgs e)
        {
            DataRowView selected = this.ReportGrid.SelectedItem as DataRowView;

            if (selected != null)
            {
                RequestReportDetailDialogForm.ShowFor(this, this.RowsOfShownRequests(new[] { selected.Row }));
            }
        }

        private List<DataRow> RowsOfShownRequests(IList<DataRow> shown)
        {
            HashSet<string> serials = new HashSet<string>(StringComparer.Ordinal);
            HashSet<DataRow> kept = new HashSet<DataRow>(shown);

            foreach (DataRow row in shown)
            {
                string serial = RequestFlowRows.SerialKey(row);

                if (serial.Trim().Length > 0)
                {
                    serials.Add(serial);
                }
            }

            List<DataRow> rows = new List<DataRow>();

            foreach (DataRow row in RequestFlowRows.LiveRows(this.ReportData.Rows))
            {
                string serial = RequestFlowRows.SerialKey(row);

                if (serial.Trim().Length > 0 ? serials.Contains(serial) : kept.Contains(row))
                {
                    rows.Add(row);
                }
            }

            return rows;
        }
    }
}
