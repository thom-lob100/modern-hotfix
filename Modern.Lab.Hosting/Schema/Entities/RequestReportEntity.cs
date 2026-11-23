using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Schema
{
    /// <summary>Request Report 의 한 줄(<c>GetRequestReport</c>, 홈 이름) — 서브번호 하나(= 만들 Lamella 하나)가 의뢰부터 TEM 까지 지나온 길이다(2026-11-20).
    /// 선언 순서가 그리드 칸 순서이고, <c>Band</c> 표시가 머리글 묶음을 끊는다(표시한 칸부터 다음 표시 전까지 같은 묶음). **묶음이 곧 단계다** —
    /// 묶음은 Request · Logistics · Process 셋이고(2026-11-22), 여기 선언한 칸만 그리드에 보인다.
    /// 작업 세 일시(<c>_PREP_TM · _START_TM · _END_TM</c>)는 리포트 정의의 <c>Job</c> 이 화면에서 한 칸으로 접고, 인디케이터에서도 작업 하나가 단계 하나다.
    /// <c>_HOLD_YN · _SCRAP_YN</c> 은 바로 앞 Lot 류 Id 칸의 표시(<c>Mark</c>)라 그리드에는 보이지 않는다.
    /// <c>REMAKE_TYP</c> 은 <c>PR</c>(기본) · <c>RE1</c> · <c>RE2</c> 다 — 같은 의뢰서의 같은 값인 줄들은 공정 네 단계의 일시가 모두 같다(2026-11-22).</summary>
    public sealed class RequestReportEntity : TableEntity
    {
        public readonly Field ReqSerialNo = RequestColumns.ReqSerialNo().Band("Request");
        public readonly Field LotId = LotColumns.LotId();
        public readonly CommonFields.Yn LotHoldYn = Field<CommonFields.Yn>("LOT_HOLD_YN");
        public readonly CommonFields.Yn LotScrapYn = Field<CommonFields.Yn>("LOT_SCRAP_YN");
        public readonly Field ReqDt = Field("REQ_DT").Caption("Request Date");
        public readonly Field AcceptDt = Field("ACCEPT_DT").Caption("Accept Date");
        public readonly Field ReqSubSerialNo = Field("REQ_SUBSERIAL_NO").Caption("SubSerial No").TopLabel("Request");
        public readonly Field WaferId = Field("WAFER_ID");
        public readonly Field SampleNm = Field("SAMPLE_NM").Caption("Sample");
        public readonly Field RecipeNm = Field("RECIPE_NM").Caption("Recipe");
        public readonly Field RemakeTyp = Field("REMAKE_TYP").Caption("Remake Type");
        public readonly Field SendTm = Field("SEND_TM").Caption("Sent At").Band("Logistics");
        public readonly Field DurableId = DurableColumns.DurableId().Caption("FOUP Id");
        public readonly Field ArrivalTm = Field("ARRIVAL_TM").Caption("Arrived");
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
        public readonly CommonFields.Yn ChipLotHoldYn = Field<CommonFields.Yn>("CHIP_LOT_HOLD_YN");
        public readonly CommonFields.Yn ChipLotScrapYn = Field<CommonFields.Yn>("CHIP_LOT_SCRAP_YN");
        public readonly Field ChipId = Field("CHIP_ID");
        public readonly CommonFields.JudgeRslt PrepJudgeRslt = Field<CommonFields.JudgeRslt>("PREP_JUDGE_RSLT").Caption("Judge");
        public readonly Field FibPrepTm = Field("FIB_PREP_TM").Caption("Prep");
        public readonly Field FibStartTm = Field("FIB_START_TM").Caption("Start");
        public readonly Field FibEndTm = Field("FIB_END_TM").Caption("End");
        public readonly Field LamellaLotId = Field("LAMELLA_LOT_ID");
        public readonly CommonFields.Yn LamellaLotHoldYn = Field<CommonFields.Yn>("LAMELLA_LOT_HOLD_YN");
        public readonly CommonFields.Yn LamellaLotScrapYn = Field<CommonFields.Yn>("LAMELLA_LOT_SCRAP_YN");
        public readonly Field WfId = WaferColumns.WfId().Caption("Lamella Id");
        public readonly CommonFields.JudgeRslt FibJudgeRslt = Field<CommonFields.JudgeRslt>("FIB_JUDGE_RSLT").Caption("Judge");
        public readonly Field TemPrepTm = Field("TEM_PREP_TM").Caption("Prep");
        public readonly Field TemStartTm = Field("TEM_START_TM").Caption("Start");
        public readonly Field TemEndTm = Field("TEM_END_TM").Caption("End");
        public readonly Field TemAnalysisRslt = Field("TEM_ANALYSIS_RSLT").Caption("Result");

        public RequestReportEntity()
        {
            this.KeyFields = Fields(this.ReqSerialNo, this.ReqSubSerialNo);
            this.Seal();
        }
    }
}
