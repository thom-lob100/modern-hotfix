using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    public partial class LabFrontForm
    {
        // 리포트 정의 — Request Report · Request Flow 와 같은 응답(GetRequestReport · 리포트 엔티티 RequestReportEntity)을 의뢰서마다 한 줄로
        // 접어 보는 대문 화면이다(2026-12-06 시안 B). 한 줄은 Serial No · Lot Id · Request · Round · W · C · L 뒤에 단계 칸 아홉이고,
        // 단계 칸은 그 의뢰서의 줄(서브번호)을 합친 값이다 — 합치는 규칙은 LabFrontRows 가 갖는다. 위에는 한 줄 요약과 Request Flow 의
        // 단계 카드, 그리드 아래에는 수와 기호 풀이 한 줄이 선다. 무엇을 채울지(조회 · 후보)는 .Server.cs 가 갖는다.
        // 화면 칸은 ListColumns(목록 표)이고, 엑셀은 아래 정의대로 만든 칸 전부(받은 줄 그대로, 서브번호 한 줄씩)다.
        protected override void DefineReport(ReportDefinition report)
        {
            RequestReportEntity row = Schemas.RequestReport;

            report.Title = "Lab Front";
            report.Environment = "AOS";
            report.EmptyText = "No requests";
            report.ExportSheetName = "Lab Front";
            report.ExportFilePrefix = "LabFront";

            // 행 키 — 엑셀 머리글(서브번호 칸)이 이 키를 쓴다.
            report.Key(row.ReqSerialNo, row.ReqSubSerialNo);

            // 병합 키 — 의뢰번호. 목록이 의뢰서 한 줄이라 합치는 칸은 없고, 고른 줄이 옅은 파랑과 왼쪽 막대로 칠해진다(그리드의 목록 모양).
            report.MergeKey(row.ReqSerialNo);

            // 조회 조건 — Request Report · Request Flow 와 같다(후보 콤보 쌍과 체크 달린 기간 둘).
            report.LabelAlignment = HorizontalAlignment.Right;
            report.Candidates(
                    report.Pick(row.ReqSerialNo).Width(125).Placeholder("All requests"),
                    report.Pick(row.LotId).Width(150).Placeholder("All lots"));
            report.DateRange("Date", Schemas.Criteria.ReqFromDt, Schemas.Criteria.ReqToDt).TopLabel("Request").Width(284).Checkable(true).LastMonths(1).Primary();
            report.DateRange("Date", Schemas.Criteria.AcceptFromDt, Schemas.Criteria.AcceptToDt).TopLabel("Accept").Width(284).Checkable(false).LastMonths(1).Primary();

            // 엑셀 칸 — Request Flow 와 같다: 리포트 엔티티의 Band 표시 순서의 칸 전부, 작업은 칸 하나.
            report.Bands(row);
            report.Job("Exchange", row.ExchangePrepTm, row.ExchangeStartTm, row.ExchangeEndTm);
            report.Job("Prep AH", row.PrepPrepTm, row.PrepStartTm, row.PrepEndTm);
            report.Job("FIB AH", row.FibPrepTm, row.FibStartTm, row.FibEndTm);
            report.Job("TEM AH", row.TemPrepTm, row.TemStartTm, row.TemEndTm);

            // 판정 — 상태바의 합친 FAIL 은 끈다(실패는 한 줄 요약과 단계 카드, 단계 칸 뒤의 빨간 칩에 종류별로 선다).
            report.Judge(Schemas.Wafer.JudgeRslt.Fail.Value, row.PrepJudgeRslt, row.FibJudgeRslt, row.TemAnalysisRslt);
            report.CountFailedRows = false;

            // 위 요약 띠는 두지 않는다 — 그 자리에 한 줄 요약과 단계 카드가 선다.
            report.ShowIndicator = false;
            report.ScreenColumns(this.ListColumns);
        }

        // 화면 칸 — 의뢰서 한 줄의 일곱 칸(Serial No · Lot Id · Request · Round · W · C · L)과 단계 칸 아홉(Sent … Scrap)이다. 모두 상태 칸
        // (GridColumnKind.Tone)이고 글자 · 머리글은 가운데 정렬, 폭은 내용에 맞춘 자동 폭이다(화면보다 넓으면 가로 스크롤). 칸 필터는
        // Serial No 에만 있다 — 받은 줄을 의뢰번호(REQ_SERIAL_NO)로 거르고 요약 · 카드 · 아래 수가 그 필터를 따른다. Prep AH · FIB AH ·
        // TEM AH 칸은 값 뒤에 실패 수 칩(빨간 ✕ n)이 붙는다 — 칩의 색은 칸 설정(ToneTagTone)이다.
        private GridColumns ListColumns(GridColumns all)
        {
            ModernDataGridColumn[] list = LabFrontRows.ListDefinitions();
            string[] names = new string[list.Length];

            for (int index = 0; index < list.Length; index++)
            {
                names[index] = list[index].DataPropertyName;
            }

            all.Hide(names);
            all.Add(list);
            all.Only(names);
            return all;
        }
    }
}
