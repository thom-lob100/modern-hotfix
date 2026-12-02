using System.Windows.Forms;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    public partial class RequestFlowForm
    {
        // 리포트 정의 — Request Report 와 같은 응답(GetRequestReport · 리포트 엔티티 RequestReportEntity)을 의뢰서 목록 · 줄 아래 계보 · 위 흐름 요약 판으로 본다(2026-12-02).
        // 무엇을 채울지(조회 · 후보)는 .Server.cs 가 갖는다. 화면 칸은 ListColumns(의뢰서 한 줄씩의 목록 표)이고, 엑셀은 아래 정의대로 만든 칸 전부(받은 줄 그대로)다.
        protected override void DefineReport(ReportDefinition report)
        {
            RequestReportEntity row = Schemas.RequestReport;

            report.Title = "Request Flow";
            report.Environment = "AOS";
            report.EmptyText = "No requests";
            report.ExportSheetName = "Request Flow";
            report.ExportFilePrefix = "RequestFlow";

            // 행 키 — 엑셀 머리글(서브번호 칸)과 상태바의 Requests 수가 이 키를 쓴다. 화면 그리드의 줄 키는 폼이 의뢰번호로 바꾼다.
            report.Key(row.ReqSerialNo, row.ReqSubSerialNo);

            // 조회 조건 — Request Report 와 같다(후보 콤보 쌍과 체크 달린 기간 둘).
            report.LabelAlignment = HorizontalAlignment.Right;
            report.Candidates(
                    report.Pick(row.ReqSerialNo).Width(125).Placeholder("All requests"),
                    report.Pick(row.LotId).Width(150).Placeholder("All lots"));
            report.DateRange("Date", Schemas.Criteria.ReqFromDt, Schemas.Criteria.ReqToDt).TopLabel("Request").Width(284).Checkable(true).LastMonths(1).Primary();
            report.DateRange("Date", Schemas.Criteria.AcceptFromDt, Schemas.Criteria.AcceptToDt).TopLabel("Accept").Width(284).Checkable(false).LastMonths(1).Primary();

            // 엑셀 칸 — 리포트 엔티티의 Band 표시(Request · Logistics · Process) 순서의 칸 전부, 작업은 칸 하나.
            report.Bands(row);
            report.Job("Exchange", row.ExchangePrepTm, row.ExchangeStartTm, row.ExchangeEndTm);
            report.Job("Prep AH", row.PrepPrepTm, row.PrepStartTm, row.PrepEndTm);
            report.Job("FIB AH", row.FibPrepTm, row.FibStartTm, row.FibEndTm);
            report.Job("TEM", row.TemPrepTm, row.TemStartTm, row.TemEndTm);

            // 판정 — FAIL 은 빨간 알약이다. 상태바의 합친 FAIL 은 끈다(실패는 목록의 세 칸에 따로 선다).
            report.Judge(Schemas.Wafer.JudgeRslt.Fail.Value, row.PrepJudgeRslt, row.FibJudgeRslt, row.TemAnalysisRslt);
            report.CountFailedRows = false;

            // 위 요약 띠는 두지 않는다 — 단계는 위 흐름 요약 판과 목록의 Now 칸이 보인다.
            report.ShowIndicator = false;
            report.ScreenColumns(this.ListColumns);
        }

        // 화면 칸 — 의뢰번호 · Lot Id 뒤에 목록 칸 일곱(Now · Time at step · Since request · Lamellas · 실패 셋). 목록 칸은 화면이 만든 값(응답 칸이 아님)이라
        // 칸 필터가 없고, 칸 필터는 받은 줄과 목록 표에 같은 이름으로 있는 Serial No · Lot Id 에만 선다. 머리글 아래 글씨는 칸의 읽는 법이다.
        private GridColumns ListColumns(GridColumns all)
        {
            RequestReportEntity row = Schemas.RequestReport;
            string[] list = RequestFlowRows.ListColumnNames();

            all.Add(RequestFlowRows.ListDefinitions());
            all.Only(row.ReqSerialNo.Name, row.LotId.Name, list[0], list[1], list[2], list[3], list[4], list[5], list[6]);
            all.Column(row.ReqSerialNo.Name, row.LotId.Name)
                    .TopLabel(string.Empty)
                    .HeaderGroup(string.Empty);
            return all;
        }
    }
}
