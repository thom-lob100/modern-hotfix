using System.Data;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Data;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Samples.Contracts;
using Modern.Lab.Samples.Services;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{
    public partial class CarrierEditForm
    {
        // DURABLE_ID
        // LOT_QTY
        // CAPA
        // FOUP_LOT_QTY
        // FOUP_CAPA
        // STUB_LOT_QTY
        // STUB_CAPA
        // LCC_LOT_QTY
        // LCC_CAPA
        private DataTable GetDurables(RequestParameters parameters)
        {
            return this.RequestFields("GetDurableList",
                    "DURABLE_TYP", parameters.Value(Schemas.Durable.DurableTyp)).Table;
        }

        // SUB_PROD_TYP
        // SLOT_NO
        // WF_ID
        // LOT_ID
        // FINGER_ID
        private DataTable GetDurableWafers(RequestParameters parameters)
        {
            return this.RequestFields("GetDurableSlotList",
                    "DURABLE_ID", parameters.Value(Schemas.Durable.DurableId),
                    "SUB_PROD_TYP", string.Empty).Table;
        }

        private DataActionResult MoveDurableWafers(DataRow source, DataRow target, RequestParameters parameters)
        {
            return this.RequestFields("EditDurable",
                    "SOURCE_ID", Schemas.Durable.DurableId.Text(source),
                    "TARGET_ID", Schemas.Durable.DurableId.Text(target),
                    "LOT_IDS", parameters.Value(Schemas.Criteria.LotIds),
                    "SOURCE_SLOT_NOS", parameters.Value(Schemas.Criteria.SlotNos),
                    "SOURCE_WAFER_IDS", parameters.Value(Schemas.Criteria.WfIds),
                    "TARGET_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetSlotNos),
                    "TARGET_WAFER_IDS", parameters.Value(Schemas.Criteria.WfIds),
                    "DESCRIPTION", parameters.Value(Schemas.Criteria.Description));
        }

        private DataActionResult MoveDurableChipLamellas(DataRow source, DataRow target, RequestParameters parameters)
        {
            return this.RequestFields("EditDurable",
                    "SOURCE_ID", Schemas.Durable.DurableId.Text(source),
                    "TARGET_ID", Schemas.Durable.DurableId.Text(target),
                    "LOT_IDS", parameters.Value(Schemas.Criteria.LotIds),
                    "SOURCE_STUB_SLOT_NOS", parameters.Value(Schemas.Criteria.StubSlotNos),
                    "SOURCE_CHIP_IDS", parameters.Value(Schemas.Criteria.ChipIds),
                    "TARGET_STUB_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetStubSlotNos),
                    "TARGET_CHIP_IDS", parameters.Value(Schemas.Criteria.ChipIds),
                    "SOURCE_LCC_SLOT_NOS", parameters.Value(Schemas.Criteria.LccSlotNos),
                    "SOURCE_LAMELLA_IDS", parameters.Value(Schemas.Criteria.LamellaIds),
                    "TARGET_LCC_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetLccSlotNos),
                    "TARGET_LAMELLA_IDS", parameters.Value(Schemas.Criteria.LamellaIds),
                    "DESCRIPTION", parameters.Value(Schemas.Criteria.Description));
        }

        private DataActionResult AlignDurableWafers(DataRow durable, RequestParameters parameters)
        {
            return this.RequestFields("AlignDurable",
                    "DURABLE_ID", Schemas.Durable.DurableId.Text(durable),
                    "WAFER_IDS", parameters.Value(Schemas.Criteria.WfIds),
                    "SOURCE_SLOT_NOS", parameters.Value(Schemas.Criteria.SlotNos),
                    "TARGET_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetSlotNos),
                    "DESCRIPTION", parameters.Value(Schemas.Criteria.Description));
        }

        private DataActionResult AlignDurableChipLamellas(DataRow durable, RequestParameters parameters)
        {
            return this.RequestFields("AlignDurable",
                    "DURABLE_ID", Schemas.Durable.DurableId.Text(durable),
                    "CHIP_IDS", parameters.Value(Schemas.Criteria.ChipIds),
                    "SOURCE_STUB_SLOT_NOS", parameters.Value(Schemas.Criteria.StubSlotNos),
                    "TARGET_STUB_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetStubSlotNos),
                    "LAMELLA_IDS", parameters.Value(Schemas.Criteria.LamellaIds),
                    "SOURCE_LCC_SLOT_NOS", parameters.Value(Schemas.Criteria.LccSlotNos),
                    "TARGET_LCC_SLOT_NOS", parameters.Value(Schemas.Criteria.TargetLccSlotNos),
                    "DESCRIPTION", parameters.Value(Schemas.Criteria.Description));
        }
    }
}
