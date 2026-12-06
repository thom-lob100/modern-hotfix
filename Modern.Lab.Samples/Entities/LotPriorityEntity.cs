using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Samples
{
    /// <summary>Equipment / Lots의 Lot 목록 — 위 열한 칸은 Lot 화면들이 함께 쓰는 칸이다. Job 역할 필드는 소스 Port <see cref="PortNm"/>·대상 Port <see cref="GoalPortNm"/>·
    /// 소스 Durable <see cref="DurableId"/>(응답 컬럼 <c>CARRIER_ID</c>)·대상 Durable <see cref="GoalDurableId"/>(<c>GOAL_CARRIER_ID</c>)다.
    /// 마지막 처리(<c>LAST_EVENT_CD</c>)는 이 화면에서 Job 배지다. 소스 Durable 의 MES 상태 <see cref="MesStatTyp"/>(<c>MES_STAT_TYP</c>)·
    /// 위치 <see cref="LocNm"/>(<c>LOC_NM</c>)는 Lot 행에 같이 오며 JobPrep Cancel 조건이 본다(2026-10-28).</summary>
    public sealed class LotPriorityEntity : TableEntity
    {
        public readonly Field LotId = LotColumns.LotId();
        public readonly CommonFields.SubProdTyp SubProdTyp = CommonColumns.SubProdTyp();
        public readonly Field ProdId = CommonColumns.ProdId();
        public readonly Field FlowId = CommonColumns.FlowId();
        public readonly Field OperId = CommonColumns.OperId();
        public readonly Field ReqSerialNo = RequestColumns.ReqSerialNo();
        public readonly LotFields.LotStatTyp LotStatTyp = LotColumns.LotStatTyp();
        public readonly LotFields.LotHoldStatCd LotHoldStatCd = LotColumns.LotHoldStatCd();
        public readonly LotFields.MesProcStatCd MesProcStatCd = LotColumns.MesProcStatCd();
        public readonly LotFields.LotProcStatCd LotProcStatCd = LotColumns.LotProcStatCd();
        public readonly CommonFields.LastEventCd LastEventCd = CommonColumns.LastEventCd().Caption("Job");
        public readonly Field EqpId = EquipmentColumns.EqpId();
        public readonly Field ChildEqpId = LotColumns.ChildEqpId();
        public readonly Field PortNm = PortColumns.PortNm();
        public readonly Field GoalPortNm = CommonColumns.GoalPortNm();
        public readonly Field DurableId = Field("CARRIER_ID").Caption("Durable Id");
        public readonly DurableFields.MesStatTyp MesStatTyp = DurableColumns.MesStatTyp().Caption("Durable MES Status");
        public readonly CommonFields.LocNm LocNm = CommonColumns.LocNm().Caption("Durable Location");
        public readonly Field GoalDurableId = Field("GOAL_CARRIER_ID").Caption("Goal Durable Id");

        // 그 Lot 의 진행 중 작업이 Job Prep 에서 도착 자리 계획을 받았는가 — Y / N(2026-12-06, 홈 이름). Y 면 Job Start · Job End 확인 창이
        // 웨이퍼 체크 목록 없이 Lot 전체로 확인한다(계획이 Lot 전체다). 응답에 없거나 Y 가 아니면 전처럼 목록이 나오고 일부만 고를 수 있다 —
        // 그룹이 아니라 작업마다 보는 것은, 계획 없이 준비된 작업도 같은 그룹에 있을 수 있어서다. 목록의 열로는 보이지 않는다.
        public readonly CommonFields.Yn SlotPlanYn = Field<CommonFields.Yn>("SLOT_PLAN_YN").Caption("Slot Plan");

        // 그 Lot 의 진행 중 작업 번호 — 작업을 다시 준비할 때마다 바뀐다(2026-12-07, 홈 이름). 확인 창을 열 때 받은 값이 작업 대상(JobExecutionTarget.JobSeq)에
        // 담겨, .Server.cs 가 Job Start · Job End · Job Prep Cancel · Job Start Cancel 전문에 되실을 수 있다 — 확인 창을 연 뒤 작업이 취소되고
        // 다시 준비됐는지를 서버가 가린다. 응답에 없으면 빈 값이다. 목록의 열로는 보이지 않는다.
        public readonly Field JobSeq = Field("JOB_SEQ");
        public readonly Field Priority = CommonColumns.Priority();
        public readonly Field CreateTm = LotColumns.CreateTm();

        public LotPriorityEntity()
        {
            // 작업 시작(JobStart)된 Lot 은 Job 배지가 돈다(2026-10-26).
            this.LastEventCd.Spin(this.LastEventCd.JobStart);
            this.KeyFields = Fields(this.LotId);
            this.ExcludeFields = Fields(this.SlotPlanYn, this.JobSeq);
            this.ComboDisplayFields = Fields(this.LotId, this.ReqSerialNo);
            this.ValueField = this.LotId;
            this.Seal();
        }
    }
}
