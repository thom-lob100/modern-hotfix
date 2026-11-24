using System.Data;

using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Samples.Services;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Samples
{
    public partial class DurableManagementForm
    {
        // 액션마다 열리는 조건 — 위에서부터 보고, 처음 막은 줄의 문구가 버튼·메뉴 툴팁에 뜬다.
        // 공통 조건은 CommonRules, 액션별 조건은 해당 목록에 추가한다. 생성 조건은 CreateReason이다.
        // 조건은 필드 조건(ActionRule.Value · NotValue · Empty)으로 적는다 — 꺼진 이유가 "Durable · 캡션: 지금 값 → needs 필요한 값"으로
        // 자동으로 나오고, 규칙 안내 창(꺼진 버튼·메뉴 항목 클릭)에 필드 · 요구 값 · 지금 값이 표로 나온다. 응답에 컬럼이 없으면 막는다(2026-10-13).
        // 다른 필드끼리의 OR 가 필요한 조건만 (DataRow durable) 판정 메서드로 적는다 — 그 줄은 안내 창에 문장으로 나온다.
        // 판정은 이 파일에서 끝난다 — 본체는 DurableActionReason 결과를 버튼·메뉴에 적용하고, 실행 직전에 다시 부른다.
        // 목록 조회가 실패한 뒤에는 모든 액션이 닫힌다(listReady — 조회 시작 때 내려가 성공 응답에만 올라간다). 조회 중에는 버튼을
        // 다시 그리지 않고(깜빡임, 2026-10-30) 실행 직전 검사와 로딩 덮개만 이 값을 본다. contents 는 선택 지속재의 내용물 표(GetDurableSlotList 전부) —
        // Exchange 의 Lot 수 · Deassign 의 Lot 조건 · Assign 의 빈 자리 계산이 읽고, 받는 중(null)이면 Exchange · Assign · Deassign 만 닫힌다.

        private const string DurableEntityName = "Durable";
        private const string LotEntityName = "Lot";
        private const string EquipmentEntityName = "Equipment";
        private const string PortEntityName = "Port";

        private static readonly ActionRule[] CommonRules = new ActionRule[0];

        // RfId — 회사 조건(2026-09-28): 새로 만든(Created) Idle 지속재에만 태그를 붙인다.
        private static readonly ActionRule[] RfIdRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Created),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle)
        };

        // Exchange · Align · Edit 의 Source 공통 — 회사 조건(2026-09-28): Normal · Idle · Full 또는 Partial · InUse.
        // Full 또는 Partial 이 "비어 있지 않다"(WF_LOAD_STAT_CD ≠ Free)를 겸한다.
        // Target 조건(Exchange · Edit 모두 Free·Available 또는 Partial·InUse. Exchange 는 Source 내용물이 전부 들어갈
        // 빈 자리가 있어야 한다 — 비어 있지 않아도 된다, 2026-11-24)은 후보 목록이 거른다 —
        // DurableManagementPresenter.Targets 와 CarrierEditPresenter.BuildTargetCandidates.
        // 목록 필드가 아니라 메서드다 — 부를 때마다 새 규칙을 만들어 액션마다 자기 목록을 갖게 한다(2026-11-24).
        // 같은 규칙을 여러 액션 목록이 함께 쓰면, 조건이 더 많은 목록(Edit)에 통째로 들어간 목록(Exchange · Align)을
        // 안내 창이 도우미 목록으로 보고 숨긴다. 조건은 여기 한 군데만 고친다.
        private static ActionRule[] SourceRules()
        {
            return new ActionRule[]
            {
                ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Normal),
                ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle),
                ActionRule.Value(DurableEntityName, Schemas.Durable.WfLoadStatCd,
                        Schemas.Durable.WfLoadStatCd.Full, Schemas.Durable.WfLoadStatCd.Partial),
                ActionRule.Value(DurableEntityName, Schemas.Durable.DurableStatCd, Schemas.Durable.DurableStatCd.InUse)
            };
        }

        // Exchange 는 Durable 의 내용물 전체를 옮긴다(FOUP · TRAY, 2026-11-19 사용자 "모든게 다 TRAY도 되야해"). 내용물에 Lot 이 둘 이상이면 닫는다(ExchangeContentsReason — Exchange 전문은 LOT_ID 하나를 싣는다,
        // 여러 Lot 이 든 Durable 은 Edit 으로 옮긴다. 2026-11-04 사용자 지시). 내용물 표에 걸친 판정이라 값 규칙이 아니고 안내 창에는 나오지 않는다.
        private static readonly ActionRule[] ExchangeRules = SourceRules();

        // Align 은 Durable 하나(FOUP · TRAY, 2026-11-19) 안에서 자리를 바꾼다(2026-11-18 사용자). 열리는 조건은 Exchange · Edit 의 Source 와 같다 — 회사 조건이 다르면 여기에 적는다.
        // Broken 은 막지 않는다 — Carrier Edit 이 제자리에 남기고 나머지만 옮긴다(CarrierEditForm.IsBrokenSubProdTyp).
        private static readonly ActionRule[] AlignRules = SourceRules();

        // Edit 은 우리 공장 지속재에만 연다 — FR_FAB_ID 는 존재 규칙이라 공백을 뺀 내용이 없어야 한다(2026-09-06).
        private static readonly ActionRule[] EditRules = Join(
            new ActionRule[]
            {
                ActionRule.Empty(DurableEntityName, Schemas.Durable.FrFabId)
            },
            SourceRules());

        // Manual Out — 스토커(STB) 안의 지속재를 자기 스토커(STB)의 아웃포트로 보낸다(사용자 2026-11-19 정의). 조건은 2026-11-09 에 Manual In 으로 받은 것이다(2026-11-19 맞바꿈):
        // 스토커에 있고(LOC_NM = InStocker) 위치 장비(자기 스토커)가 있으며(EQP_ID 있음) 폐기 아니고 반송이 걸려 있지 않은(TRANS_YN = N — 컬럼이 없거나 비어도 막는다) 지속재.
        // 아웃포트는 Manual Out 창이 자기 스토커의 포트 목록에서 고른다(DurableManualOutDialogForm).
        // 반송이 걸려 있으면(TRANS_YN = Y) Manual In · Manual Out 은 닫히고 Cancel 만 된다(2026-11-05) — 값 규칙이라 "Durable · Transport: Y → needs N" 으로 보인다(2026-11-10).
        private static readonly ActionRule[] ManualOutRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.LocNm, Schemas.Durable.LocNm.InStocker),
            ActionRule.NotEmpty(DurableEntityName, Schemas.Durable.EqpId),
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.DurableStatCd, Schemas.Durable.DurableStatCd.Scrapped),
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransYn, Schemas.Durable.TransYn.N)
        };

        // Manual In Cancel — 회사 조건(2026-11-04): 적재 요청(TRANS_LAST_EVENT_DESC = EISMHS_LOAD_REQ)이 아직 끝나지 않은
        // (TRANS_MOVE_STAT_CD Request · Requested · Scheduled · Moving) 지속재만 취소한다.
        private static readonly ActionRule[] ManualInCancelRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransLastEventDesc, Schemas.Durable.TransLastEventDesc.EisMhsLoadReq),
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransMoveStatCd,
                    Schemas.Durable.TransMoveStatCd.Request, Schemas.Durable.TransMoveStatCd.Requested,
                    Schemas.Durable.TransMoveStatCd.Scheduled, Schemas.Durable.TransMoveStatCd.Moving)
        };

        // Manual Out Cancel — 회사 조건(2026-11-04): 반출 요청(TRANS_LAST_EVENT_DESC = EISMHS_UNLOAD_REQ)이 아직 끝나지 않은 지속재만 취소한다(이동 상태는 위와 같다).
        private static readonly ActionRule[] ManualOutCancelRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransLastEventDesc, Schemas.Durable.TransLastEventDesc.EisMhsUnloadReq),
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransMoveStatCd,
                    Schemas.Durable.TransMoveStatCd.Request, Schemas.Durable.TransMoveStatCd.Requested,
                    Schemas.Durable.TransMoveStatCd.Scheduled, Schemas.Durable.TransMoveStatCd.Moving)
        };

        // Manual In — 다른 장비나 다른 스토커(STB)의 지속재를 목적지 스토커(STB)의 인포트로 보낸다(사용자 2026-11-19 정의). 조건은 2026-11-10 에 Manual Out 으로 받은 것이다(2026-11-19 맞바꿈):
        // 베이가 아닌 곳(LOC_NM ≠ InBay)에서 포트에 실려 있고(EQP_ID · PORT_NM 있음) 폐기 아니며 반송이 걸려 있지 않은(TRANS_YN = N) 지속재.
        // 실린 자리의 장비 조건 MCS_ITG_YN(Y) · COMM_STAT_TYP(OnLineRemote) · EQP_MES_STAT_TYP(Up)과 포트 조건 ACSS_TYP(Auto) · PORT_STAT_NM(UP) · VIRT_PORT_YN(N)은
        // Durable 행에 같이 오는 값으로 보고, 안내 창에는 Equipment · Port 로 보인다. 포트가 빈 지속재(스토커 선반 안)는 닫힌다.
        // ACSS_TYP + PORT_TYP 가 Manual + Output 인 조합은 ACSS_TYP = Auto 가 먼저 막으므로 따로 적지 않는다.
        // 목적지 스토커(STB)와 인포트는 Manual In 창이 서버가 준 목록에서 고른다(DurableManualInDialogForm).
        private static readonly ActionRule[] ManualInRules =
        {
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.LocNm, Schemas.Durable.LocNm.InBay),
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.DurableStatCd, Schemas.Durable.DurableStatCd.Scrapped),
            ActionRule.NotEmpty(DurableEntityName, Schemas.Durable.EqpId),
            ActionRule.NotEmpty(DurableEntityName, Schemas.Durable.PortNm),
            ActionRule.Value(DurableEntityName, Schemas.Durable.TransYn, Schemas.Durable.TransYn.N),
            ActionRule.Value(EquipmentEntityName, Schemas.Durable.McsItgYn, Schemas.EquipmentExt.McsItgYn.Y),
            ActionRule.Value(EquipmentEntityName, Schemas.Durable.CommStatTyp, Schemas.EquipmentExt.CommStatTyp.OnLineRemote),
            ActionRule.Value(EquipmentEntityName, Schemas.Durable.EqpMesStatTyp, Schemas.EquipmentExt.MesStatTyp.Up),
            ActionRule.Value(PortEntityName, Schemas.Durable.AcssTyp, Schemas.PortDet.AcssTyp.Auto),
            ActionRule.Value(PortEntityName, Schemas.Durable.PortStatNm, Schemas.PortDet.PortStatNm.Up),
            ActionRule.Value(PortEntityName, Schemas.Durable.VirtPortYn, Schemas.PortDet.VirtPortYn.N)
        };

        // Hold — 회사 조건(2026-10-17): Normal · Idle · 예약(Reserved)되지 않은 지속재. Release — Hold · Idle 지속재.
        private static readonly ActionRule[] HoldRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Normal),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle),
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.DurableStatCd, Schemas.Durable.DurableStatCd.Reserved)
        };

        private static readonly ActionRule[] ReleaseRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Hold),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle)
        };

        // Adjust 는 Normal(NotOnHold) 지속재에만 연다(사용자 2026-10-15).
        private static readonly ActionRule[] AdjustRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Normal)
        };

        // Scrap — 회사 조건(2026-10-15): Idle · Free(빈 지속재) · Hold 또는 Normal.
        private static readonly ActionRule[] ScrapRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle),
            ActionRule.Value(DurableEntityName, Schemas.Durable.WfLoadStatCd, Schemas.Durable.WfLoadStatCd.Free),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp,
                    Schemas.Durable.MesStatTyp.Hold, Schemas.Durable.MesStatTyp.Normal)
        };

        // Deassign — 회사 조건(2026-10-28): FOUP 이고 Normal · Idle · 비어 있지 않은(WF_LOAD_STAT_CD ≠ Free) 지속재.
        // 내용물의 Lot 조건(모든 Lot 이 MES_PROC_STAT_CD WAIT 이고, Released·NotOnHold 또는 Scrapped·Emptied — 2026-10-28)은
        // DeassignContentsReason 이 본다 — 내용물 표의 여러 행(Lot 상태 컬럼 LOT_STAT_TYP · LOT_HOLD_STAT_CD · MES_PROC_STAT_CD)에
        // 걸친 판정이라 값 규칙이 아니고, 안내 창에는 나오지 않으며 처음 막은 Lot 이 툴팁 사유로 나온다.
        private static readonly ActionRule[] DeassignRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.DurableTyp, Schemas.Durable.DurableTyp.Foup),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Normal),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle),
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.WfLoadStatCd, Schemas.Durable.WfLoadStatCd.Free)
        };

        // Assign — 회사 조건(2026-10-28): FOUP 이고 Normal · Idle · 가득 차지 않은(WF_LOAD_STAT_CD ≠ Full) 지속재.
        // Lot 조건(Released · NotOnHold · 실리지 않은 Lot · 자리)은 서버가 AssignDurable 에서 판정한다 — 창은 거르지 않는다(2026-10-28).
        // 빈 자리는 내용물 표에서 세므로(기본 Slot 값) 받는 중(null)이면 Assign 도 닫힌다.
        private static readonly ActionRule[] AssignRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.DurableTyp, Schemas.Durable.DurableTyp.Foup),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Normal),
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesProcStatCd, Schemas.Durable.MesProcStatCd.Idle),
            ActionRule.NotValue(DurableEntityName, Schemas.Durable.WfLoadStatCd, Schemas.Durable.WfLoadStatCd.Full)
        };

        private const string NoDurableSelected = "Select a durable first.";

        private const string ListLoading = "The list is still loading.";

        private const string ContentsLoading = "The contents are still loading.";

        private const string NoLotInContents = "The durable has no lot to deassign.";

        // Scrap Cancel — 회사 조건(2026-10-28): MES_STAT_TYP 가 Scrapped 인 지속재에만 연다. 되돌릴 수 있는지는 서버가 판정한다.
        private static readonly ActionRule[] ScrapCancelRules =
        {
            ActionRule.Value(DurableEntityName, Schemas.Durable.MesStatTyp, Schemas.Durable.MesStatTyp.Scrapped)
        };

        // 선택 없이 생성할 때도 평가한다. 공통 행 조건과 분리하고 저장 직전에도 같은 함수를 쓴다.
        private static string CreateReason()
        {
            return null;
        }

        // Change Destination — 선택한 Durable 과 무관하게 연다(2026-11-11 사용자). 창이 반송 요청 목록을 받아 MOVE_STAT_CD Request · Requested · Scheduled 만 보인다
        // (DurableChangeDestDialogForm.Rules.cs). 이 화면이 막을 조건이 생기면 여기에 적는다.
        private static string ChangeDestReason()
        {
            return null;
        }

        internal static string DurableActionReason(string actionKey, DataRow durable, DataTable contents, bool listReady)
        {
            if (!listReady)
            {
                return ListLoading;
            }

            if (!DurableManagementPresenter.IsActionKey(actionKey))
            {
                return "This action is not supported.";
            }

            if (actionKey == DurableManagementPresenter.ActionCreate)
            {
                return CreateReason();
            }

            if (actionKey == DurableManagementPresenter.ActionChangeDest)
            {
                return ChangeDestReason();
            }

            string reason = ActionRule.Check(CommonRules, durable, NoDurableSelected)
                    ?? ActionRule.Check(RulesFor(actionKey), durable, NoDurableSelected);

            if (reason == null && actionKey == DurableManagementPresenter.ActionExchange)
            {
                reason = ExchangeContentsReason(contents);
            }

            if (reason == null && actionKey == DurableManagementPresenter.ActionDeassign)
            {
                reason = DeassignContentsReason(contents);
            }

            if (reason == null && actionKey == DurableManagementPresenter.ActionAssign && contents == null)
            {
                reason = ContentsLoading;
            }

            return reason;
        }

        // 내용물의 Lot 이 둘 이상이면 막는다 — Exchange 전문은 LOT_ID 하나만 싣는다. Lot 이 없거나 하나면 연다(Carrier Editor 가 다시 본다).
        // 깨진 단위(BrokenWafer · BrokenChip)가 하나라도 있어도 막는다 — 장비로 옮길 수 없어 내용물 전부를 옮기는 Exchange 를 쓰지 않는다(2026-11-18 사용자).
        // 판정은 Carrier Edit 과 같은 CarrierEditForm.IsBrokenSubProdTyp 이다.
        private static string ExchangeContentsReason(DataTable contents)
        {
            if (contents == null)
            {
                return ContentsLoading;
            }

            foreach (DataRow row in contents.Rows)
            {
                if (CarrierEditForm.IsBrokenSubProdTyp(Schemas.DurableWafer.SubProdTyp.Text(row)))
                {
                    return "The durable holds broken wafers. Exchange cannot move them. Use Edit.";
                }
            }

            int lots = DurableDeassignDialogForm.DistinctLotIds(contents).Length;

            return lots > 1
                    ? "The durable holds " + lots.ToString("N0") + " lots. Exchange sends one lot. Use Edit."
                    : null;
        }

        // 내용물의 모든 Lot 이 WAIT 이고 (Released 이면서 NotOnHold) 또는 Scrapped · Emptied 여야 연다. Lot 이 하나도 없으면 막는다.
        private static string DeassignContentsReason(DataTable contents)
        {
            if (contents == null)
            {
                return ContentsLoading;
            }

            bool anyLot = false;

            foreach (DataRow row in contents.Rows)
            {
                string lotId = Schemas.DurableWafer.LotId.Text(row);

                if (lotId.Length == 0)
                {
                    continue;
                }

                anyLot = true;

                if (!Schemas.DurableWafer.MesProcStatCd.Is(row, Schemas.DurableWafer.MesProcStatCd.Wait))
                {
                    return LotReason(lotId, Schemas.DurableWafer.MesProcStatCd, row,
                            Schemas.DurableWafer.MesProcStatCd.Wait.Value);
                }

                if (Schemas.DurableWafer.LotStatTyp.Is(row, Schemas.DurableWafer.LotStatTyp.Released))
                {
                    if (!Schemas.DurableWafer.LotHoldStatCd.Is(row, Schemas.DurableWafer.LotHoldStatCd.NotOnHold))
                    {
                        return LotReason(lotId, Schemas.DurableWafer.LotHoldStatCd, row,
                                Schemas.DurableWafer.LotHoldStatCd.NotOnHold.Value);
                    }

                    continue;
                }

                if (!Schemas.DurableWafer.LotStatTyp.Is(row, Schemas.DurableWafer.LotStatTyp.Scrapped)
                        && !Schemas.DurableWafer.LotStatTyp.Is(row, Schemas.DurableWafer.LotStatTyp.Emptied))
                {
                    return LotReason(lotId, Schemas.DurableWafer.LotStatTyp, row,
                            Schemas.DurableWafer.LotStatTyp.Released.Value + ", "
                            + Schemas.DurableWafer.LotStatTyp.Scrapped.Value + " or "
                            + Schemas.DurableWafer.LotStatTyp.Emptied.Value);
                }
            }

            return anyLot ? null : NoLotInContents;
        }

        // 값 규칙의 사유와 같은 꼴 — "Lot <Id> · 캡션: 지금 값 → needs 요구 값". 응답에 컬럼이 없으면 지금 값은 missing.
        private static string LotReason(string lotId, Field field, DataRow row, string needs)
        {
            string value = row.Table.Columns.Contains(field.Name) ? field.Text(row) : string.Empty;

            return LotEntityName + " " + lotId + " · " + field.CaptionSetting + ": "
                    + (value.Length == 0 ? "missing" : value) + " → needs " + needs;
        }

        private static ActionRule[] RulesFor(string actionKey)
        {
            switch (actionKey)
            {
                case DurableManagementPresenter.ActionRfId:
                    return RfIdRules;

                case DurableManagementPresenter.ActionExchange:
                    return ExchangeRules;

                case DurableManagementPresenter.ActionEdit:
                    return EditRules;

                case DurableManagementPresenter.ActionAlign:
                    return AlignRules;

                case DurableManagementPresenter.ActionManualIn:
                    return ManualInRules;
                case DurableManagementPresenter.ActionManualOut:
                    return ManualOutRules;
                case DurableManagementPresenter.ActionManualInCancel:
                    return ManualInCancelRules;
                case DurableManagementPresenter.ActionManualOutCancel:
                    return ManualOutCancelRules;
                case DurableManagementPresenter.ActionHold:
                    return HoldRules;
                case DurableManagementPresenter.ActionRelease:
                    return ReleaseRules;
                case DurableManagementPresenter.ActionAdjust:
                    return AdjustRules;
                case DurableManagementPresenter.ActionScrap:
                    return ScrapRules;
                case DurableManagementPresenter.ActionScrapCancel:
                    return ScrapCancelRules;
                case DurableManagementPresenter.ActionDeassign:
                    return DeassignRules;
                case DurableManagementPresenter.ActionAssign:
                    return AssignRules;
            }

            return null;
        }

        private static ActionRule[] Join(ActionRule[] first, ActionRule[] second)
        {
            ActionRule[] joined = new ActionRule[first.Length + second.Length];
            first.CopyTo(joined, 0);
            second.CopyTo(joined, first.Length);
            return joined;
        }
    }
}
