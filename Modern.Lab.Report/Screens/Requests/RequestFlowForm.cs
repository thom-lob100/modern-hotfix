using System;
using System.Collections.Generic;
using System.Data;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Report
{
    public partial class RequestFlowForm : ReportFormBase
    {
        private RequestFlowHeader header;
        private List<GridRowDetail> lineage;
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
            this.ReportGrid.RowKeyMember = Schemas.RequestReport.ReqSerialNo.Name;
            this.header = new RequestFlowHeader();
            this.ShowHeader(this.header, RequestFlowHeader.FoldedHeight);
        }

        protected override void PrepareRows(DataTable rows)
        {
            this.asOf = DateTime.Now;
        }

        protected override DataTable ListRows(DataTable received)
        {
            this.lineage = RequestFlowLineage.Of(received);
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
                this.lineage = null;
                this.ReportGrid.RowDetails = null;
                this.header.Clear();
                return;
            }

            this.header.Show(RequestFlowKpi.Of(rows), this.asOf);
            this.ReportGrid.RowDetails = this.lineage;
        }
    }
}
