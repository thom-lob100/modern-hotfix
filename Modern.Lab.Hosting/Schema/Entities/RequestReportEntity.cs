using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Schema
{
    /// <summary>Request Report 의 한 줄(<c>GetRequestReport</c>, 홈 이름) — 서브번호 하나(= 만들 Lamella 하나)가 의뢰부터 TEM 까지 지나온 길이다(2026-11-20).
    /// 선언 순서가 그리드 칸 순서이고, <c>Band</c> 표시가 머리글 묶음을 끊는다(표시한 칸부터 다음 표시 전까지 같은 묶음). **묶음이 곧 단계다** —
    /// 묶음은 Request · Logistics · Process 셋이고(2026-11-22), 여기 선언한 칸만 그리드에 보인다.
    /// 작업 세 일시(<c>_PREP_TM · _START_TM · _END_TM</c>)는 리포트 정의의 <c>Job</c> 이 화면에서 한 칸으로 접고, 인디케이터에서도 작업 하나가 단계 하나다.
    /// Hold · Scrap 판정 칸(<c>_YN</c>)은 두지 않는다(2026-12-01). Scrap 은 일시 칸 <c>SCRAP_TM</c> 이다 — 그 줄이 끝난(Done) 때다(2026-12-03).
    /// 일시 순서는 의뢰(<c>REQ_TM</c>) → 발송 → 도착 → 접수(<c>RECPT_TM</c>) → Lot 생성이다 — 접수 일시는 의뢰서마다 하나지만 Logistics 묶음의 도착 뒤에 선다(2026-12-03).
    /// <c>REMAKE_TYPE</c> 은 <c>PR</c>(기본) · <c>RE1</c> · <c>RE2</c> 다 — 같은 의뢰서의 같은 값인 줄들은 공정 네 단계의 일시가 모두 같다(2026-11-22).</summary>
    public sealed class RequestReportEntity : TableEntity
    {
        public readonly Field ReqSerialNo = RequestColumns.ReqSerialNo().Band("Request");
        public readonly Field LotId = LotColumns.LotId();
        public readonly Field ReqTm = Field("REQ_TM").Caption("Request Date");
        public readonly Field ReqSubSerialNo = Field("REQ_SUBSERIAL_NO").Caption("SubSerial No").TopLabel("Request");
        public readonly Field WfId = WaferColumns.WfId();
        public readonly Field SampleNm = Field("SAMPLE_NM").Caption("Sample");
        public readonly Field RecipeNm = Field("RECIPE_NM").Caption("Recipe");
        public readonly Field RemakeType = Field("REMAKE_TYPE").Caption("Remake Type");
        public readonly Field SendTm = Field("SEND_TM").Caption("Sent At").Band("Logistics");
        public readonly Field DurableId = DurableColumns.DurableId().Caption("FOUP Id");
        public readonly Field ArrivalTm = Field("ARRIVAL_TM").Caption("Arrived");
        public readonly Field RecptTm = Field("RECPT_TM").Caption("Accept Date");
        public readonly Field CreateTm = LotColumns.CreateTm();
        public readonly Field ExchangePrepTm = Field("EXCHANGE_PREP_TM").Caption("Prep").Band("Process");
        public readonly Field ExchangeStartTm = Field("EXCHANGE_START_TM").Caption("Start");
        public readonly Field ExchangeEndTm = Field("EXCHANGE_END_TM").Caption("End");
        public readonly Field ExchangeTgtDurableId = Field("EXCHANGE_TGT_DURABLE_ID").Caption("Target FOUP Id");
        public readonly Field PrepPrepTm = Field("PREP_PREP_TM").Caption("Prep");
        public readonly Field PrepStartTm = Field("PREP_START_TM").Caption("Start");
        public readonly Field PrepEndTm = Field("PREP_END_TM").Caption("End");
        public readonly Field PrepTgtDurableId = Field("PREP_TGT_DURABLE_ID").Caption("Target Tray Id");
        public readonly Field ChipLotId = Field("CHIP_LOT_ID");
        public readonly Field ChipWfId = Field("CHIP_WF_ID").Caption("Chip Id");
        public readonly CommonFields.JudgeRslt PrepJudgeRslt = Field<CommonFields.JudgeRslt>("PREP_JUDGE_RSLT").Caption("Judge");
        public readonly Field FibPrepTm = Field("FIB_PREP_TM").Caption("Prep");
        public readonly Field FibStartTm = Field("FIB_START_TM").Caption("Start");
        public readonly Field FibEndTm = Field("FIB_END_TM").Caption("End");
        public readonly Field LamellaLotId = Field("LAMELLA_LOT_ID");
        public readonly Field LamellaWfId = Field("LAMELLA_WF_ID").Caption("Lamella Id");
        public readonly CommonFields.JudgeRslt FibJudgeRslt = Field<CommonFields.JudgeRslt>("FIB_JUDGE_RSLT").Caption("Judge");
        public readonly Field TemPrepTm = Field("TEM_PREP_TM").Caption("Prep");
        public readonly Field TemStartTm = Field("TEM_START_TM").Caption("Start");
        public readonly Field TemEndTm = Field("TEM_END_TM").Caption("End");
        public readonly Field TemAnalysisRslt = Field("TEM_ANALYSIS_RSLT").Caption("Result");
        public readonly Field ScrapTm = Field("SCRAP_TM").Caption("Scrap");

        public RequestReportEntity()
        {
            this.KeyFields = Fields(this.ReqSerialNo, this.ReqSubSerialNo);
            this.Seal();
        }
    }
}
