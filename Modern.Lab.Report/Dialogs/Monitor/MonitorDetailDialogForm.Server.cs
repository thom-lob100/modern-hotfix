using System.Data;
using System.Text;

namespace Modern.Lab.Report
{
    public partial class MonitorDetailDialogForm
    {
        private DataTable GetLotHistory(string lotId)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotHistory");
            request.Append(" LOT_ID=").Append(lotId);
            return this.Request(request.ToString()).Table;
        }

        private DataTable GetWafers(string lotId)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotWaferList");
            request.Append(" LOT_ID=").Append(lotId);
            return this.Request(request.ToString()).Table;
        }
    }
}
