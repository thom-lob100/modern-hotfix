using System;
using System.Collections.Generic;
using System.Data;
using Modern.Lab.Data;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Samples.Contracts;
using Modern.Lab.Samples.Services;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{
    public partial class CarrierEditForm
    {
        // 회사 조건은 CommonReason(공통), MoveReason(이동), AlignReason(Durable 안 자리 정렬)에 추가한다.
        // 조건과 차단 문구를 if 한 덩이로 붙인다. 빈 문자열이면 허용, 첫 사유가 버튼 툴팁에 나온다.
        // sourceCarrier/targetCarrier는 선택한 Carrier 원본 행이다. 회사 컬럼은 이 행에서 읽는다.
        // 키·맵·미리보기 준비 확인은 본체에서 먼저 수행한다.

        // 공통 업무 조건. 지금은 추가 제한이 없다. 회사 조건을 넣으면 Move·Align에 함께 적용된다.
        private static string CommonReason(
                CarrierEditEntryMode mode, DataRow sourceCarrier, DataRow targetCarrier,
                string durableTyp, DataTable source, DataTable target, DataTable staged)
        {
            return string.Empty;
        }

        // Move 전용 업무 조건. Align 에는 적용되지 않는다. 전부 옮기는 것도 Move 다 — Exchange 는 없앴다(2026-11-25 사용자 "하나로 합치자").
        private static string MoveReason(
                CarrierEditEntryMode mode, DataRow sourceCarrier, DataRow targetCarrier,
                string durableTyp, DataTable source, DataTable target, DataTable staged)
        {
            return MoveLotReason(source, staged);
        }

        // Lot 하나는 여러 Durable 에 나뉠 수 없다(2026-11-19 사용자) — 스테이징한 Lot 은 Source 에 있는 그 Lot 의 내용물 전부여야 한다.
        // 깨진 단위가 든 Lot 은 깨진 단위를 옮길 수 없으므로 이 Durable 밖으로 나가지 못한다(같은 날 사용자 — 폐기 · Deassign 만 된다).
        // FOUP · TRAY 모두 본다. Lot Id 가 빈 행은 세지 않는다. 같은 Durable 안에서 자리만 바꾸는 Align 에는 적용하지 않는다.
        private static string MoveLotReason(DataTable source, DataTable staged)
        {
            if (source == null || staged == null)
            {
                return string.Empty;
            }

            foreach (string lotId in DistinctLotIds(staged))
            {
                int held = 0;
                bool broken = false;

                foreach (DataRow row in source.Rows)
                {
                    if (!string.Equals(Schemas.DurableWafer.LotId.Text(row), lotId, StringComparison.Ordinal)
                            || Schemas.DurableWafer.WfId.Text(row).Length == 0)
                    {
                        continue;
                    }

                    held++;
                    broken = broken || IsBrokenSubProdTyp(
                            TableHelper.CellText(row, CarrierEditPresenter.OriginalSubProdTypColumn));
                }

                if (broken)
                {
                    return "Lot " + lotId + " holds broken wafers. It cannot leave this carrier.";
                }

                int moving = 0;

                foreach (DataRow row in staged.Rows)
                {
                    if (string.Equals(Schemas.DurableWafer.LotId.Text(row), lotId, StringComparison.Ordinal)
                            && Schemas.DurableWafer.WfId.Text(row).Length > 0)
                    {
                        moving++;
                    }
                }

                if (moving < held)
                {
                    return "Lot " + lotId + ": " + moving.ToString("N0") + " of " + held.ToString("N0")
                            + " staged. A lot moves as a whole.";
                }
            }

            return string.Empty;
        }

        // Job Prep 전용 업무 조건(2026-12-06 사용자) — 장비 Lot 화면의 Job Prep 이 이 화면을 열어 결정 Lot 의 도착 자리를 정한다.
        // Lot 통째 이동 · 깨진 단위 · 빈 자리 수는 Move 와 같은 판정(MoveReason · 본체)을 그대로 지난다. 여기에는 Job Prep 에만 있는 것을 적는다.
        // 1) 목표 Durable 은 서버 후보 목록에서 골랐어도 Edit 의 Target 조건을 지난다(같은 날 사용자 "풉리스트가 있어도 룰 조건은 있는게 좋아").
        //    조건에 안 맞아도 Target 칸에는 그 Id 가 그대로 보이고, 사유가 버튼 툴팁과 하단 문구에 나온다.
        // 2) 결정 Lot 의 내용물이 Source 에 없으면 준비할 것이 없다.
        // 3) 결정 Lot 에 깨진 단위가 있으면 Move 와 같은 사유로 닫는다 — 자동으로 올릴 때 깨진 단위는 빠지므로, 전부 깨진 Lot 은
        //    올라간 것이 없어 본체가 "먼저 올려라"는 안내를 낸다. 손으로 올릴 수 없는 모드라 그 안내로는 할 수 있는 일이 없다(2026-12-06 코덱스 b91931ff).
        // 4) TRAY 의 LCC 슬롯은 통째로 옮겨진다 — 결정 Lot 이 다른 Lot 과 한 슬롯을 같이 쓰면 그 Lot 만 준비할 수 없다.
        // source 가 null 이면 맵을 아직 받지 못한 것이라 2) ~ 4) 는 보지 않는다.
        private static string JobPrepReason(
                DataRow targetCarrier, string targetId, string currentFacId, string lotId, DataTable source)
        {
            string targetReason = JobPrepTargetReason(targetCarrier, targetId, currentFacId);

            if (targetReason.Length > 0)
            {
                return targetReason;
            }

            if (source == null)
            {
                return string.Empty;
            }

            string lamella = Schemas.DurableLamella.SubProdTyp.Lamella.Value;
            List<string> lotLccSlots = new List<string>();
            bool held = false;
            bool broken = false;

            foreach (DataRow row in source.Rows)
            {
                if (Schemas.DurableWafer.WfId.Text(row).Length == 0
                        || !string.Equals(Schemas.DurableWafer.LotId.Text(row), lotId, StringComparison.Ordinal))
                {
                    continue;
                }

                held = true;
                broken = broken || IsBrokenSubProdTyp(
                        TableHelper.CellText(row, CarrierEditPresenter.OriginalSubProdTypColumn));

                if (Schemas.DurableWafer.SubProdTyp.Text(row) == lamella)
                {
                    lotLccSlots.Add(Schemas.DurableWafer.SlotNo.Text(row));
                }
            }

            if (!held)
            {
                return "Lot " + lotId + " has nothing in this carrier. Refresh the job screen and try again.";
            }

            if (broken)
            {
                return "Lot " + lotId + " holds broken wafers. It cannot leave this carrier.";
            }

            foreach (DataRow row in source.Rows)
            {
                string otherLotId = Schemas.DurableWafer.LotId.Text(row);

                if (Schemas.DurableWafer.WfId.Text(row).Length > 0
                        && Schemas.DurableWafer.SubProdTyp.Text(row) == lamella
                        && otherLotId.Length > 0
                        && !string.Equals(otherLotId, lotId, StringComparison.Ordinal)
                        && lotLccSlots.Contains(Schemas.DurableWafer.SlotNo.Text(row)))
                {
                    return "Lot " + lotId + " shares LCC slot " + Schemas.DurableWafer.SlotNo.Text(row)
                            + " with lot " + otherLotId + ". A slot moves as a whole, so this lot cannot be prepared alone.";
                }
            }

            return string.Empty;
        }

        // 목표 Durable 의 Target 조건 — Edit 의 Target 후보 조건(CarrierEditPresenter.TargetCandidateReason: 수량이 맞고 · Normal · Idle 이고 ·
        // Free · Available 또는 Partial · InUse 이고 · 빈 자리가 있다)과 우리 공장 것(IsTargetOfCurrentFab)을 같은 순서로 본다.
        // 회사 조건을 더하려면 이 메서드에 if 한 덩이로 붙인다.
        private static string JobPrepTargetReason(DataRow targetCarrier, string targetId, string currentFacId)
        {
            if (targetCarrier == null)
            {
                return "Target carrier " + targetId + " is not in the carrier list. Refresh the job screen and try again.";
            }

            string candidateReason = CarrierEditPresenter.TargetCandidateReason(targetCarrier);

            if (candidateReason.Length > 0)
            {
                return "Target carrier " + targetId + " " + candidateReason + ".";
            }

            if (!IsTargetOfCurrentFab(targetCarrier, currentFacId))
            {
                return "Target carrier " + targetId + " belongs to another fab.";
            }

            return string.Empty;
        }

        // Align 전용 업무 조건. 같은 Durable 안에서 자리만 바꾼다(FOUP · TRAY). 지금은 추가 제한이 없다.
        private static string AlignReason(
                CarrierEditEntryMode mode, DataRow sourceCarrier, DataRow targetCarrier,
                string durableTyp, DataTable source, DataTable target, DataTable staged)
        {
            return string.Empty;
        }

        // 깨진 단위(2026-11-18 사용자) — FOUP 안에 정상 Wafer 와 섞인 BrokenWafer · BrokenChip 은 장비로 옮길 수 없어 이 화면에서 옮기지 않는다.
        // 손으로는 옮길 수 있다고 들었으나 우선 막는다(같은 날 사용자 "3번으로 우선" — 손으로 옮긴 기록 방법은 docs/OPEN.md).
        // 맵에서 회색 칸으로 제자리에 남고 고르거나 끌 수 없으며, Move All · Align 은 이 단위를 빼고 옮긴다.
        // 판정은 맵 응답의 원래 SUB_PROD_TYP 으로 한다. 회사 값이 다르면 CommonFields.SubProdTyp 의 두 값을 고친다.
        internal static bool IsBrokenSubProdTyp(string subProdTyp)
        {
            string value = (subProdTyp ?? string.Empty).Trim();

            return string.Equals(value, Schemas.DurableWafer.SubProdTyp.BrokenWafer.Value, StringComparison.Ordinal)
                    || string.Equals(value, Schemas.DurableWafer.SubProdTyp.BrokenChip.Value, StringComparison.Ordinal);
        }

        // Target 콤보 후보 조건(2026-09-29 사용자 확정) — FR_FAB_ID 가 비어 있거나 현재 공장(CurrentFacId)과 같은 Durable 만 후보로 남긴다.
        // 기존 후보 조건(Normal·Idle·빈 자리)은 Presenter 가 먼저 본다.
        internal static bool IsTargetOfCurrentFab(DataRow target, string currentFacId)
        {
            string fab = Schemas.Durable.FrFabId.Text(target);

            return fab.Length == 0
                    || string.Equals(fab, (currentFacId ?? string.Empty).Trim(), StringComparison.Ordinal);
        }

    }
}
