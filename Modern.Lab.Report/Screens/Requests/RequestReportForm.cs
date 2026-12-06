using System;
using System.Collections.Generic;
using System.Data;
using Modern.Lab.Controls.Wpf.Data;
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
            this.header = new RequestFlowHeader();
            this.ShowHeader(this.header, RequestFlowHeader.PanelHeight);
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
