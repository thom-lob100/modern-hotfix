using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    public partial class RequestFlowForm
    {
        // 리포트 정의 — Request Report 와 같은 응답(GetRequestReport · 리포트 엔티티 RequestReportEntity)을 서브번호(라멜라)마다 한 줄로 보고,
        // 단계 칸 아홉에 끝난 시각 · 실패 시각 · 지금 머문 시간을 적는다(2026-12-03 시안 B). 줄은 랏 → 의뢰서 → 회차 → 서브번호 순이고 랏마다
        // 첫 줄 위에 랏 띠(그리드의 RowBands — 칸 이름은 목록 표의 FLOW_LOT_KEY)가 선다. 위에는 작은 KPI 카드, 그리드 아래에는 시간 기준 단계 표시가
        // 선다(2026-12-03 시안 C). 줄을 두 번 누르면 그 의뢰서의 가지 팝업(RequestFlowBranchDialogForm)이 뜬다.
        // 마지막 단계 Scrap 은 응답의 SCRAP_TM 이다 — 그 줄이 끝난(Done) 때다(2026-12-03 사용자 "스크랩은 scrap_tm으로 줄게" · "done의 의미야").
        // 무엇을 채울지(조회 · 후보)는 .Server.cs 가 갖는다. 화면 칸은 ListColumns(목록 표)이고, 엑셀은 아래 정의대로 만든 칸 전부(받은 줄 그대로)다.
        protected override void DefineReport(ReportDefinition report)
        {
            RequestReportEntity row = Schemas.RequestReport;

            report.Title = "Request Flow";
            report.Environment = "AOS";
            report.EmptyText = "No requests";
            report.ExportSheetName = "Request Flow";
            report.ExportFilePrefix = "RequestFlow";

            // 행 키 — 엑셀 머리글(서브번호 칸)과 상태바의 Requests 수가 이 키를 쓴다.
            report.Key(row.ReqSerialNo, row.ReqSubSerialNo);

            // 병합 키 — 의뢰번호가 같은 줄이 한 묶음이다. 줄을 고르면 그 의뢰서 줄이 모두 칠해지고, 선은 의뢰서 사이에만 선다.
            // 합치는 칸은 Serial No · Lot Id 둘뿐이다(ListColumns).
            report.MergeKey(row.ReqSerialNo);

            // 조회 조건 — Request Report 와 같다(후보 콤보 쌍과 체크 달린 기간 둘).
            report.LabelAlignment = HorizontalAlignment.Right;
            report.Candidates(
                    report.Pick(row.ReqSerialNo).Width(125).Placeholder("All requests"),
                    report.Pick(row.LotId).Width(150).Placeholder("All lots"));
            report.DateRange("Date", Schemas.Criteria.ReqFromDt, Schemas.Criteria.ReqToDt).TopLabel("Request").Width(284).Checkable(true).LastMonths(1).Primary();
            report.DateRange("Date", Schemas.Criteria.AcceptFromDt, Schemas.Criteria.AcceptToDt).TopLabel("Accept").Width(284).Checkable(false).LastMonths(1).Primary();

            // 엑셀 칸 — 리포트 엔티티의 Band 표시(Request · Logistics · Process) 순서의 칸 전부(맨 끝 Scrap 포함), 작업은 칸 하나.
            report.Bands(row);
            report.Job("Exchange", row.ExchangePrepTm, row.ExchangeStartTm, row.ExchangeEndTm);
            report.Job("Prep AH", row.PrepPrepTm, row.PrepStartTm, row.PrepEndTm);
            report.Job("FIB AH", row.FibPrepTm, row.FibStartTm, row.FibEndTm);
            report.Job("TEM AH", row.TemPrepTm, row.TemStartTm, row.TemEndTm);

            // 판정 — 상태바의 합친 FAIL 은 끈다(실패는 위 단계 표시의 세 단계와 단계 칸의 빨간 알약에 따로 선다).
            report.Judge(Schemas.Wafer.JudgeRslt.Fail.Value, row.PrepJudgeRslt, row.FibJudgeRslt, row.TemAnalysisRslt);
            report.CountFailedRows = false;

            // 위 요약 띠는 두지 않는다 — 단계는 단계 칸과 위 단계 표시가 보인다.
            report.ShowIndicator = false;
            report.ScreenColumns(this.ListColumns);
        }

        // 화면 칸 — Serial No · Lot Id · Round · Sub No · Wafer Id · Sample 뒤에 단계 칸 아홉(Accept … TEM AH · Scrap).
        // 단계 칸은 화면이 만든 값이라 칸 필터가 없다. 칸 필터는 Serial No · Lot Id 에만 둔다 — 다른 칸으로 거르면 의뢰서 첫 줄에만 있는 물류 칸이 잘린다.
        // 단계 칸 색: 끝난 단계는 보통 글자, 실패는 빨강, 지금 단계는 파랑(사흘 넘게 머물면 주황), 종료 일시만 있고 판정이 비면 회색 No result.
        private GridColumns ListColumns(GridColumns all)
        {
            RequestReportEntity row = Schemas.RequestReport;
            List<string> names = new List<string>();

            foreach (Field field in RequestFlowRows.Copied())
            {
                names.Add(field.Name);
            }

            names.AddRange(RequestFlowRows.StepColumns);
            all.Add(RequestFlowRows.StepDefinitions());
            all.Only(names.ToArray());
            all.Column(row.RemakeType.Name).Caption("Round");
            all.Column(row.ReqSubSerialNo.Name).Caption("Sub No");

            foreach (ModernDataGridColumn column in all.ToArray())
            {
                bool request = string.Equals(column.DataPropertyName, row.ReqSerialNo.Name, StringComparison.Ordinal)
                        || string.Equals(column.DataPropertyName, row.LotId.Name, StringComparison.Ordinal);
                column.TopLabel = string.Empty;
                column.HeaderGroup = string.Empty;
                column.MergeCells = request;
                column.AllowFilter = request;
            }

            return all;
        }
    }
}
