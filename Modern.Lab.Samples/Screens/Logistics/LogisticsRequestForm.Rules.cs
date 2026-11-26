using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using Modern.Lab.Hosting;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Data;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Samples.Services;
using Modern.Lab.WinForms.Controls.Data;

using Modern.Lab.Hosting.Messaging;

namespace Modern.Lab.Samples
{
    public partial class LogisticsRequestForm
    {
        // 회사의 Receive / Create 조건 — 위에서부터 보고 처음 막은 사유가 메뉴 툴팁·실행 직전 경고에 나온다(null이면 허용).
        // 판정은 이 파일에서 끝난다 — 행 표식(ApplyActionRules)·메뉴·셀 버튼·일괄 처리 직전 재판정이 모두 이 함수를 부른다.
        internal static string LogisticsActionReason(DataRow row, string step)
        {
            if (row == null)
            {
                return "Select a lot first.";
            }

            bool received = TableHelper.CellText(row, Schemas.Logistics.RecvYn.Name).Trim() == "Y"
                    || TableHelper.CellText(row, Schemas.Logistics.RecvTm.Name).Trim().Length > 0;
            bool linked = TableHelper.CellText(row, Schemas.Logistics.ReqSerialNo.Name).Trim().Length > 0;
            bool created = TableHelper.CellText(row, Schemas.Logistics.ProcYn.Name).Trim() == "Y";
            bool notified = LogisticsRequestPresenter.IsNotified(row);

            switch (step)
            {
                case "Receive":
                    if (received)
                    {
                        return "The lot is already received.";
                    }

                    return notified ? null : "The lot has not been sent yet.";

                case "Create":
                    if (!received)
                    {
                        return "The lot is not received yet.";
                    }

                    if (!linked)
                    {
                        return "The lot has no linked request.";
                    }

                    if (created)
                    {
                        return "The lot is already created.";
                    }

                    if (HasOtherLotRequest(row) && !IsPartialWafer(row))
                    {
                        return "Only a PartialWafer lot can add a request.";
                    }

                    return HasEarlierRequest(row)
                            ? "An earlier request of this lot must be processed first."
                            : null;

                default:
                    return "This action is not supported.";
            }
        }

        internal static bool CanProcessRow(DataRow row, string step)
        {
            return LogisticsActionReason(row, step) == null;
        }

        // 추가의뢰 조건 — Lot 의 의뢰 번호(LOT_REQ_SERIAL_NO)가 있고 의뢰서의 REQ_SERIAL_NO 와 다르며, Lot 의 SUB_PROD_TYP 가 PartialWafer 다.
        // 맞으면 Create 가 열린 행의 버튼·메뉴가 Add Request 로 나오고 Create 전문 대신 AddRequest 전문을 보낸다.
        // 번호는 다른데 PartialWafer 가 아니면 Create 도 Add Request 도 열리지 않는다(위 LogisticsActionReason 의 Create 마지막 사유).
        internal static bool IsAddRequest(DataRow row)
        {
            return HasOtherLotRequest(row) && IsPartialWafer(row);
        }

        private static bool HasOtherLotRequest(DataRow row)
        {
            string lotReqSerialNo = Schemas.Logistics.LotReqSerialNo.Text(row);

            return lotReqSerialNo.Length > 0 && lotReqSerialNo != Schemas.Logistics.ReqSerialNo.Text(row);
        }

        // 같은 Lot 에 의뢰서가 여러 줄이면 REQ_TM 이 이른 줄부터 차례로 처리한다(Create 도 Add Request 도). REQ_TM 이 같으면 REQ_SERIAL_NO 가 작은 줄이 먼저다.
        // 앞선 줄이 모두 처리(PROC_YN = Y)돼야 다음 줄이 열린다. 응답에 REQ_TM 이 없거나 그 줄의 REQ_TM 이 비어 있으면 보지 않는다.
        // 의뢰가 연결되지 않은 줄 · REQ_TM 이 빈 줄은 비교 대상이 아니다. 조회 응답 전체에서 한 번 계산해 줄마다 표식(REQ_WAIT)으로 남긴다.
        internal static void MarkRequestOrder(DataTable logistics)
        {
            if (logistics == null)
            {
                return;
            }

            TableHelper.EnsureColumn(logistics, LogisticsRequestPresenter.RequestWaitColumn, typeof(bool));

            bool hasRequestTime = logistics.Columns.Contains(Schemas.Logistics.ReqTm.Name);
            Dictionary<string, DataRow> firstPending = new Dictionary<string, DataRow>(StringComparer.Ordinal);
            Dictionary<string, DateTime> firstPendingTime = new Dictionary<string, DateTime>(StringComparer.Ordinal);

            foreach (DataRow row in logistics.Rows)
            {
                row[LogisticsRequestPresenter.RequestWaitColumn] = false;

                DateTime requested;

                if (!hasRequestTime || !IsPendingRequest(row) || !TryRequestTime(row, out requested))
                {
                    continue;
                }

                string lotId = Schemas.Logistics.LotId.Text(row);
                DataRow first;

                if (!firstPending.TryGetValue(lotId, out first)
                        || requested < firstPendingTime[lotId]
                        || (requested == firstPendingTime[lotId] && string.CompareOrdinal(
                                Schemas.Logistics.ReqSerialNo.Text(row), Schemas.Logistics.ReqSerialNo.Text(first)) < 0))
                {
                    firstPending[lotId] = row;
                    firstPendingTime[lotId] = requested;
                }
            }

            foreach (DataRow row in logistics.Rows)
            {
                DateTime requested;
                DataRow first;

                if (hasRequestTime && IsPendingRequest(row) && TryRequestTime(row, out requested)
                        && firstPending.TryGetValue(Schemas.Logistics.LotId.Text(row), out first)
                        && !object.ReferenceEquals(first, row))
                {
                    row[LogisticsRequestPresenter.RequestWaitColumn] = true;
                }
            }
        }

        private static bool IsPendingRequest(DataRow row)
        {
            return row.RowState != DataRowState.Deleted && row.RowState != DataRowState.Detached
                    && Schemas.Logistics.ReqSerialNo.Text(row).Length > 0
                    && TableHelper.CellText(row, Schemas.Logistics.ProcYn.Name).Trim() != "Y";
        }

        private static bool HasEarlierRequest(DataRow row)
        {
            return row.Table != null && row.Table.Columns.Contains(LogisticsRequestPresenter.RequestWaitColumn)
                    && TableHelper.FlagSet(row, LogisticsRequestPresenter.RequestWaitColumn);
        }

        private static bool TryRequestTime(DataRow row, out DateTime requested)
        {
            object value = row[Schemas.Logistics.ReqTm.Name];

            if (value is DateTime)
            {
                requested = (DateTime)value;
                return true;
            }

            return DateTime.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out requested);
        }

        private static bool IsPartialWafer(DataRow row)
        {
            return Schemas.Logistics.SubProdTyp.Is(row, Schemas.Logistics.SubProdTyp.PartialWafer);
        }

        internal static void ApplyActionRules(DataRow row)
        {
            row[LogisticsRequestPresenter.ReceiveCanColumn] = CanProcessRow(row, "Receive");
            row[LogisticsRequestPresenter.CreateCanColumn] = CanProcessRow(row, "Create");
            row[LogisticsRequestPresenter.AddRequestColumn] = IsAddRequest(row);
        }
    }
}
