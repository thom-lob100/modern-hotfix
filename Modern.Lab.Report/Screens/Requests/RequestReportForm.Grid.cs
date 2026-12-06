using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting.Reporting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    public partial class RequestReportForm
    {
        // 리포트 정의 — 리포트가 적는 것은 제목 · 행 키 · 조건 · 리포트 엔티티 · 병합 키 · 분할 레일 · 작업 · 판정 · 칸 세로선뿐이다.
        // 표는 Request Flow 와 같은 목록 모양이고 위에는 Request Flow 의 단계 카드가 선다(2026-12-06 — 폼 생성자와 OnRowsShown).
        // 칸 순서 · 캡션 · 묶음은 리포트 엔티티 한 장(RequestReportEntity, Hosting Schema/Entities)이 정한다 — 칸을 더하거나 빼거나
        // 묶음을 바꾸려면 그 엔티티의 선언 줄을 고친다(묶음은 첫 칸의 .Band("…") 표시). 엔티티에 없는 응답 칸은 그리드에 보이지 않는다.
        // 묶음이 곧 단계다 — 한 줄이 왼쪽에서 오른쪽으로 읽히고, 값이 없는 칸은 비어 있다. 화면이 단계를 추리지 않는다.
        // 무엇을 채울지(조회 · 후보)는 .Server.cs 가 갖는다.
        protected override void DefineReport(ReportDefinition report)
        {
            RequestReportEntity row = Schemas.RequestReport;

            report.Title = "Request Report";
            report.Environment = "AOS";
            report.EmptyText = "No requests";
            report.ExportSheetName = "Request Report";
            report.ExportFilePrefix = "RequestReport";
            report.Key(row.ReqSerialNo, row.ReqSubSerialNo);

            // 조회 조건 — Lot Management 와 같은 후보 콤보 쌍(Serial No 가 자식, Lot Id 가 부모)과 체크 달린 기간 둘.
            // 콤보의 모양도 Lot Management 와 같다 — 라벨은 칸 선언에서 읽고(Request / Serial No · Lot Id) 오른쪽 정렬로 편집기에 붙으며,
            // 폭은 Serial No 125 · Lot Id 150, 빈 콤보에는 안내 글자가 보인다. 의뢰번호와 Lot 은 1 : 1 이다(Lot 이 아직 없는 의뢰서는 Lot 이 빈다).
            // 날짜 라벨도 두 줄이다(Request / Date · Accept / Date) — 라벨 칸이 좁아져 조건이 한 줄에 더 들어간다.
            // 기간 칸은 284 다(두 날짜와 프리셋 단추가 잘리지 않는 가장 좁은 폭) — 창 폭 1536 부터 네 조건이 한 줄이다.
            // 체크를 끄면 그 날짜는 빈 값으로 나간다. 날짜 · 체크가 바뀌면 후보를 다시 받는다.
            report.LabelAlignment = HorizontalAlignment.Right;
            report.Candidates(
                    report.Pick(row.ReqSerialNo).Width(125).Placeholder("All requests"),
                    report.Pick(row.LotId).Width(150).Placeholder("All lots"));
            report.DateRange("Date", Schemas.Criteria.ReqFromDt, Schemas.Criteria.ReqToDt).TopLabel("Request").Width(284).Checkable(true).LastMonths(1).Primary();
            report.DateRange("Date", Schemas.Criteria.AcceptFromDt, Schemas.Criteria.AcceptToDt).TopLabel("Accept").Width(284).Checkable(false).LastMonths(1).Primary();

            // 묶음 = 리포트 엔티티의 Band 표시(Request · Logistics · Process).
            // Request 묶음은 마스터(Serial No · Lot Id · Request Date) 다음에 디테일(SubSerial No · Wafer Id · Sample · Recipe · Remake Type) 순이다.
            // 접수 일시(Accept Date)는 의뢰서마다 하나지만 일시 순서(Request → Sent → Arrived → Accept → Create)를 따라 Logistics 묶음의 Arrived 뒤에 선다.
            report.Bands(row);

            // 병합 키 — 의뢰번호. 같은 의뢰서의 줄들 안에서 위아래 값이 같은 칸이 모두 한 칸으로 합쳐 보인다(의뢰서를 넘어서는 합치지 않는다).
            // 의뢰서에 하나뿐인 값(Lot · 신청 · 접수 · 물류)은 의뢰서마다 한 칸이 되고, 공정 칸은 REMAKE_TYPE(PR · RE1 · RE2) 덩어리마다 한 칸이 된다 —
            // 같은 REMAKE_TYPE 인 줄들은 공정 네 단계의 일시가 모두 같다. 이 줄을 지우면 아무 칸도 합치지 않는다.
            report.MergeKey(row.ReqSerialNo);

            // 분할 레일 — 그리드 맨 왼쪽의 좁은 칸(머리글 W C L). 한 줄 = 만들 Lamella 하나이고, 그 줄에서 새로 시작하는 Wafer · Chip · Lamella 에 점이 선다.
            // 위 줄과 같은 Wafer · 같은 Chip 이면 점 대신 세로선으로 이어진다. 점은 그 Id(Wafer Id · Chip Id · Lamella Id)가 있으면 채운 점, 아직 없으면 빈 점이다.
            // 같은 Wafer = 같은 의뢰번호 + 같은 Wafer Id, 같은 Chip = 같은 Wafer 안의 같은 샘플명이다.
            // 의뢰번호나 Wafer Id 가 빈 줄은 어느 줄과도 잇지 않고, 샘플명이 빈 줄은 Chip 줄만 잇지 않는다(Wafer 줄은 이어진다).
            // RailSplit 줄 — Remake Type 이 바뀌면 Chip 줄을 끊는다(다시 만든 Chip 으로 본다, Wafer 줄은 이어진다). 빈 값끼리는 같은 값이다.
            // 이 줄을 지우면 Remake Type 이 달라도 같은 샘플명이면 한 Chip 으로 잇는다. 네 줄을 모두 지우면 레일 칸이 없다.
            report.RailCaption = "W C L";
            report.RailLane(row.WfId, row.ReqSerialNo, row.WfId);
            report.RailLane(row.ChipWfId, row.SampleNm);
            report.RailSplit(row.RemakeType);
            report.RailLeaf(row.LamellaWfId);

            // 작업 — 준비 · 시작 · 종료 세 일시가 화면에서 칸 하나다. 머리글은 작업 이름이고 값은 가장 뒤 상태와 그 일시다(Job Start 2026-11-22 08:30).
            // 시작은 파란 알약 + 도는 테두리, 준비는 옅은 파란 알약, 종료는 글자다. 정렬 · 필터 · 찾기 · 엑셀은 이 글자 그대로다.
            report.Job("Exchange", row.ExchangePrepTm, row.ExchangeStartTm, row.ExchangeEndTm);
            report.Job("Prep AH", row.PrepPrepTm, row.PrepStartTm, row.PrepEndTm);
            report.Job("FIB AH", row.FibPrepTm, row.FibStartTm, row.FibEndTm);
            report.Job("TEM", row.TemPrepTm, row.TemStartTm, row.TemEndTm);

            // 판정 — FAIL 은 빨간 알약이고 상태바의 FAIL 행 수에 들어간다. 그 밖의 값은 글자다.
            report.Judge(Schemas.Wafer.JudgeRslt.Fail.Value, row.PrepJudgeRslt, row.FibJudgeRslt, row.TemAnalysisRslt);

            // 위 인디케이터 띠는 두지 않는다(2026-12-06) — 그 자리에 Request Flow 의 단계 카드가 선다. 띠와 함께 고른 줄 요약 · 경과 시간 ·
            // 묶음 칩도 없다. 상태바의 Requests · FAIL 수는 그대로다.
            report.ShowIndicator = false;

            // 칸마다 왼쪽에 옅은 세로선을 긋는다. 화면과 엑셀은 같은 칸 정의를 쓴다(엑셀에는 선이 없다).
            report.Columns(ColumnLines);
        }

        // 칸 세로선 — 맨 왼쪽 칸(W C L)만 빼고 모든 칸의 왼쪽에 선다. 합쳐진 칸과 묶음 경계(Request │ Logistics │ Process)도 같은 선이다.
        private static GridColumns ColumnLines(GridColumns all)
        {
            ModernDataGridColumn[] columns = all.ToArray();

            for (int index = 1; index < columns.Length; index++)
            {
                columns[index].LeftLine = true;
            }

            return all;
        }
    }
}
