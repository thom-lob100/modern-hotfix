using System.Data;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{
    public partial class EquipmentJobDialogForm
    {
        private DataTable GetWafers(DataRow source)
        {
            return this.RequestFields("GetLotWaferList",
                    "LOT_ID", Schemas.LotPriority.LotId.Text(source)).Table;
        }
    }
}
