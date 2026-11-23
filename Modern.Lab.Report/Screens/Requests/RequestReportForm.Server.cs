using System.Data;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Report
{
    public partial class RequestReportForm
    {
        // REQ_SERIAL_NO
        // REQ_SUBSERIAL_NO
        protected override DataTable RequestReport(RequestParameters parameters)
        {
            return this.RequestFields("GetRequestReport",
                    "REQ_SERIAL_NO", parameters.Value(Schemas.RequestReport.ReqSerialNo),
                    "LOT_ID", parameters.Value(Schemas.RequestReport.LotId),
                    "REQ_FROM_DT", parameters.Value(Schemas.Criteria.ReqFromDt),
                    "REQ_TO_DT", parameters.Value(Schemas.Criteria.ReqToDt),
                    "ACCEPT_FROM_DT", parameters.Value(Schemas.Criteria.AcceptFromDt),
                    "ACCEPT_TO_DT", parameters.Value(Schemas.Criteria.AcceptToDt)).Table;
        }

        // REQ_SERIAL_NO
        // LOT_ID
        protected override DataTable RequestCandidates(RequestParameters parameters)
        {
            return this.RequestFields("GetRequestReportCandidates",
                    "REQ_FROM_DT", parameters.Value(Schemas.Criteria.ReqFromDt),
                    "REQ_TO_DT", parameters.Value(Schemas.Criteria.ReqToDt),
                    "ACCEPT_FROM_DT", parameters.Value(Schemas.Criteria.AcceptFromDt),
                    "ACCEPT_TO_DT", parameters.Value(Schemas.Criteria.AcceptToDt)).Table;
        }
    }
}
