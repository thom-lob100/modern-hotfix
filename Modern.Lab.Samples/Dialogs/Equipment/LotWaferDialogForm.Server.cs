using System.Data;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{
    public partial class LotWaferDialogForm
    {
        // WF_ID
        private DataTable GetWafers(DataRow lot)
        {
            return this.RequestFields("GetLotWaferList",
                    "LOT_ID", Schemas.LotPriority.LotId.Text(lot)).Table;
        }

        // LOT_ID
        // LAST_EVENT_CD
        private DataTable GetJobLot(DataRow lot)
        {
            return this.RequestFields("GetJobLotList",
                    "LOT_ID", Schemas.LotPriority.LotId.Text(lot)).Table;
        }

        // LOT_ID
        // LAST_EVENT_CD
        private DataTable GetGroupJobLot(DataRow lot, RequestParameters parameters)
        {
            return this.RequestFields("GetJobLotList",
                    "EQP_GRP_ID", parameters.Value(Schemas.EquipmentPriority.EqpGrpId),
                    "LOT_ID", Schemas.LotPriority.LotId.Text(lot)).Table;
        }
    }
}
