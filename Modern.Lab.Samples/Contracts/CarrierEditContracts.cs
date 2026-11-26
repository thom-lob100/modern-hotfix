using System;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Hosting.ResponseContracts;
using Modern.Lab.Samples.Services;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples.Contracts
{
    public static class CarrierEditContracts
    {
        public const string CarrierTable = "CarrierEdit.GetCarriers.Carrier";
        public const string SourceMapTable = "CarrierEdit.GetCarrierWafers.SourceMap";
        public const string TargetMapTable = "CarrierEdit.GetCarrierWafers.TargetMap";

        public static ResponseContractSet Build()
        {
            return Build(Schemas.Durable.DurableTyp.Foup.Value);
        }

        public static ResponseContractSet Build(string durableTyp)
        {
            ColumnAliasCatalog aliases = new ColumnAliasCatalog();

            return new ResponseContractSet.Builder(aliases)
                    .Table(Carriers(durableTyp))
                    .Table(Map(SourceMapTable, durableTyp))
                    .Table(Map(TargetMapTable, durableTyp))
                    .Build();
        }

        private static TableContract Carriers(string durableTyp)
        {
            TableContract contract = new TableContract(CarrierTable)
                    .Key(Schemas.Durable.DurableId)
                    .Standard(Schemas.Durable.DurableTyp)
                    .RequireNumeric(Schemas.Durable.LotQty, Schemas.Durable.Capa);

            if (string.Equals(durableTyp, Schemas.Durable.DurableTyp.Tray.Value, StringComparison.Ordinal))
            {
                return contract.RequireNumeric(
                        Schemas.Durable.StubLotQty,
                        Schemas.Durable.StubCapa,
                        Schemas.Durable.LccLotQty,
                        Schemas.Durable.LccCapa);
            }

            return contract.RequireNumeric(
                    Schemas.Durable.FoupLotQty, Schemas.Durable.FoupCapa);
        }

        private static TableContract Map(string tableId, string durableTyp)
        {
            TableContract contract = new TableContract(tableId)
                    .Key(CarrierEditPresenter.MapKeyColumn)
                    .Numeric(Schemas.DurableWafer.SlotNo)
                    .Require(Schemas.DurableWafer.LotId)
                    .Standard(
                            Schemas.DurableWafer.SubProdTyp,
                            Schemas.DurableWafer.WfId);

            if (string.Equals(durableTyp, Schemas.Durable.DurableTyp.Tray.Value, StringComparison.Ordinal))
            {
                return contract.Standard(
                        Schemas.DurableLamella.FingerId, Schemas.DurableLamella.FingerIndex);
            }

            return contract;
        }
    }
}
