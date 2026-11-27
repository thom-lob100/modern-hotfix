using System.Data;
using System.Text;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{
    public partial class LotHistoryForm
    {
        // LOT_ID
        // PARENT_LOT_ID
        private DataTable GetLotTree(string keyword)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotTree");
            request.Append(" KEYWORD=").Append(keyword);
            return this.Request(request.ToString()).Table;
        }

        // LOT_ID
        private DataTable GetLotIdCandidates(string keyword)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotIdCandidates");
            request.Append(" KEYWORD=").Append(keyword);
            return this.Request(request.ToString()).Table;
        }

        private DataTable GetLotHistory(string lotId)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotHistory");
            request.Append(" LOT_ID=").Append(lotId);
            return this.Request(request.ToString()).Table;
        }

        // WF_ID
        // SLOT_NO
        private DataTable GetWafers(string lotId)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotWaferList");
            request.Append(" LOT_ID=").Append(lotId);
            return this.Request(request.ToString()).Table;
        }

        private DataTable GetWaferHistory(string lotId, string wfId)
        {
            StringBuilder request = new StringBuilder();
            request.Append("GetLotWaferHistory");
            request.Append(" LOT_ID=").Append(lotId);
            request.Append(" WF_ID=").Append(wfId);
            return this.Request(request.ToString()).Table;
        }
    }
}
