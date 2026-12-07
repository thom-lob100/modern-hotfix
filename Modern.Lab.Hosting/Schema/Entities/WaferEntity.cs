using System.Data;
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

        /// <summary>
        /// 그 웨이퍼의 이벤트 — Lot 행과 같은 값이다(응답 칸 <c>LAST_EVENT_CD</c>, 홈 이름 — 회사 칸 이름이 다르면 이 줄을 바꾼다).
        /// 진행 중 작업에 든 웨이퍼인지는 이 값으로 안다(<see cref="InJob"/>, 2026-12-07 — <c>JOB_TGT_YN</c> 으로는 읽지 않는다).
        /// </summary>
        public readonly CommonFields.LastEventCd LastEventCd = CommonColumns.LastEventCd();

        /// <summary>
        /// Job Prep 확인 창이 처음에 체크해 둘 웨이퍼인지 — Y/N. 서버가 정해 준다(2026-12-07 사용자 "작업준비 때 자동으로 일부만
        /// 선택되게 해야 되는 것도 있어"). Y 줄이 하나라도 있으면 그 줄만 체크하고, 하나도 없으면(칸이 없거나 전부 N 이면) 표시가 없는 것이라
        /// 전부 체크한다. 이 칸의 뜻은 이 한 가지다 — 작업이 걸린 뒤의 대상은 이 칸이 아니라 <see cref="LastEventCd"/> 로 안다.
        /// </summary>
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
            this.ExcludeFields = Fields(this.LastEventCd, this.JobTgtYn, this.FingerPosition, this.SampleNm, this.RecipeNm, this.RemakeType);
            this.ComboDisplayFields = Fields(this.WfId);
            this.ValueField = this.WfId;
            this.Seal();
        }

        /// <summary>
        /// 그 줄이 진행 중 작업(Job Prep 에서 정한 대상)에 든 웨이퍼인지 — 이벤트가 JobPrep · Reserved · JobStart 중 하나다.
        /// 응답에 이벤트 칸이 없으면 false 다.
        /// </summary>
        /// <param name="row">웨이퍼 목록의 한 줄.</param>
        /// <returns>작업에 든 웨이퍼면 true.</returns>
        public bool InJob(DataRow row)
        {
            if (row == null || !row.Table.Columns.Contains(this.LastEventCd.Name))
            {
                return false;
            }

            return this.LastEventCd.Is(row, this.LastEventCd.JobPrep)
                    || this.LastEventCd.Is(row, this.LastEventCd.Reserved)
                    || this.LastEventCd.Is(row, this.LastEventCd.JobStart);
        }
    }
}
