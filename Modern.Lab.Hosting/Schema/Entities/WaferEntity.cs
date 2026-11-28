using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Schema
{
    public sealed class WaferEntity : TableEntity
    {
        public readonly Field WfId = WaferColumns.WfId();
        public readonly Field SlotNo = CommonColumns.SlotNo();
        public readonly CommonFields.SubProdTyp SubProdTyp = CommonColumns.SubProdTyp();
        public readonly Field LotId = LotColumns.LotId();
        public readonly CommonFields.JudgeRslt JudgeRslt = CommonColumns.JudgeRslt();
        public readonly Field ReqSerialNo = RequestColumns.ReqSerialNo();

        /// <summary>이번 작업(Job Prep 에서 고른 대상)에 든 웨이퍼인지 — Y/N. 장비랏의 웨이퍼 팝업이 읽는다(2026-11-26).</summary>
        public readonly CommonFields.Yn JobTgtYn = Field<CommonFields.Yn>("JOB_TGT_YN").Caption("Job Target");

        /// <summary>Lamella 의 핑거 위치(Top · Left · Right) — 웨이퍼 팝업이 Finger Id 아래에 보인다.</summary>
        public readonly DurableFields.FingerPosition FingerPosition = Field<DurableFields.FingerPosition>("FINGER_POSITION").Caption("Position").TopLabel("Finger");

        /// <summary>Sample 값(C · E1 · 8 · 12 중 하나) — 서버가 웨이퍼마다 내려준다.</summary>
        public readonly Field SampleNm = Field("SAMPLE_NM").Caption("Sample");

        /// <summary>Recipe 이름 — 서버가 웨이퍼마다 내려준다.</summary>
        public readonly Field RecipeNm = Field("RECIPE_NM").Caption("Recipe");

        /// <summary>PR · RE1 · RE2 중 하나 — 서버가 웨이퍼마다 내려준다(2026-11-26 사용자 "REMAKE_TYPE이야").</summary>
        public readonly Field RemakeType = Field("REMAKE_TYPE").Caption("Remake Type");

        public WaferEntity()
        {
            this.KeyFields = Fields(this.WfId);
            // 웨이퍼 레일(Lot Id 팝업 · Job 확인 창) 전용 칸 — 같은 응답(GetLotWaferList)을 쓰는 다른 표(Lot Management ·
            // Lot History · Lab Monitor 상세)에는 보이지 않게 한 번에 뺀다. FINGER_ID 는 선언하지 않아 지금처럼 보인다.
            this.ExcludeFields = Fields(this.JobTgtYn, this.FingerPosition, this.SampleNm, this.RecipeNm, this.RemakeType);
            this.ComboDisplayFields = Fields(this.WfId);
            this.ValueField = this.WfId;
            this.Seal();
        }
    }
}
