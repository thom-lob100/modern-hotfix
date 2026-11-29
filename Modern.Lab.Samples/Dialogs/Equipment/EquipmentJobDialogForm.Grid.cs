using System;
using System.Data;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Data;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Samples
{
    public partial class EquipmentJobDialogForm
    {
        // Job 확인 창 목록의 한 줄 — Lot Id 팝업과 같은 레일 줄(LotWaferDialogForm.RailEntry: 슬롯 · Id · Sample · Recipe ·
        // Remake, Lamella 는 Finger)에, 줄 오른쪽 상태 글자 자리의 REQ_SUBSERIAL_NO(예: 222222-333)를 더한다 — 체크하지 않은 줄에도
        // 보인다. 레일에 자리가 없는 나머지 응답 칸은 예전 표가 보이던 그대로(응답 순서, 엔티티의 숨김 칸과 색 보조 칸 제외) 줄 풍선에
        // "캡션: 값" 으로 더한다(값이 있을 때만). 모두 체크 = Lot 전체(WfIds 빈 값), 일부 체크 = 고른 WF_ID 만.
        private static WaferRailEntry WaferEntry(DataRow row, bool lamella)
        {
            WaferRailEntry entry = LotWaferDialogForm.RailEntry(row, lamella);
            entry.StateText = TableHelper.CellText(row, Schemas.Sample.ReqSubSerialNo.Name).Trim();

            foreach (DataColumn column in row.Table.Columns)
            {
                if (!IsOnRail(column.ColumnName, lamella) && !IsHidden(column.ColumnName))
                {
                    entry.ToolTip = WithColumn(entry.ToolTip, row, column.ColumnName);
                }
            }

            return entry;
        }

        private static bool IsOnRail(string name, bool lamella)
        {
            return SameName(name, Schemas.Wafer.WfId.Name)
                    || SameName(name, Schemas.Wafer.SlotNo.Name)
                    || SameName(name, Schemas.Sample.ReqSubSerialNo.Name)
                    || (lamella && SameName(name, Schemas.JudgeResult.FingerId.Name));
        }

        private static bool IsHidden(string name)
        {
            if (name.EndsWith("_COLOR", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (Field field in Schemas.Wafer.ExcludeFields)
            {
                if (SameName(name, field.Name))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SameName(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        // 캡션은 표 헤더와 같은 출처 — 엔티티 선언, 없으면 캡션 사전, 그것도 없으면 이름 풀이. 위 · 아래 작은 글씨는 한 줄로 잇는다.
        private static string WithColumn(string toolTip, DataRow row, string name)
        {
            string value = TableHelper.CellText(row, name).Trim();

            if (value.Length == 0)
            {
                return toolTip;
            }

            Field declared = null;

            foreach (Field field in Schemas.Wafer.AllFields)
            {
                if (SameName(name, field.Name))
                {
                    declared = field;
                    break;
                }
            }

            string caption = GridCaptionCatalog.PlainCaption(
                    (declared == null ? null : declared.TopLabelSetting) ?? GridCaptionCatalog.ResolveTopLabel(name),
                    (declared == null ? null : declared.CaptionSetting) ?? GridCaptionCatalog.Resolve(name) ?? GridCaptionCatalog.Humanize(name),
                    (declared == null ? null : declared.BottomLabelSetting) ?? GridCaptionCatalog.ResolveBottomLabel(name));
            string line = caption + ": " + value;
            return string.IsNullOrEmpty(toolTip) ? line : toolTip + Environment.NewLine + line;
        }

        private static bool IsLamella(DataRow lot, DataTable wafers)
        {
            return KindOf(lot, wafers) == Schemas.Wafer.SubProdTyp.Lamella.Value;
        }

        // Lot 하나는 한 종류(Wafer · Chip · Lamella)다. 결정 Lot 행(GetJobLotList)의 SUB_PROD_TYP 로 캡션을 고르고,
        // 그 칸이 없으면 목록 첫 행의 SUB_PROD_TYP, 둘 다 없으면 Wafer 다.
        private static string WaferIdCaption(DataRow lot, DataTable wafers)
        {
            string kind = KindOf(lot, wafers);

            if (kind == Schemas.Wafer.SubProdTyp.Chip.Value)
            {
                return "Chip Id";
            }

            if (kind == Schemas.Wafer.SubProdTyp.Lamella.Value)
            {
                return "Lamella Id";
            }

            return "Wafer Id";
        }

        private static string WaferCardCaption(DataRow lot, DataTable wafers)
        {
            return WaferIdCaption(lot, wafers).Replace(" Id", string.Empty) + " List";
        }

        private static string KindOf(DataRow lot, DataTable wafers)
        {
            if (lot != null && lot.Table.Columns.Contains(Schemas.LotPriority.SubProdTyp.Name)
                    && Schemas.LotPriority.SubProdTyp.Text(lot).Length > 0)
            {
                return Schemas.LotPriority.SubProdTyp.Text(lot);
            }

            if (wafers == null || wafers.Rows.Count == 0 || !wafers.Columns.Contains(Schemas.Wafer.SubProdTyp.Name))
            {
                return string.Empty;
            }

            return Schemas.Wafer.SubProdTyp.Text(wafers.Rows[0]);
        }
    }
}
