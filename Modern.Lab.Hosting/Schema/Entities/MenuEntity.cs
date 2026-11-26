using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Hosting.Schema
{
    /// <summary>
    /// 메뉴 패널(<c>ModernMenuPanelForm</c>, Ctrl+Shift+M)이 읽는 메뉴 목록 — 평면 자기참조 표(메뉴 · 부모 메뉴)이고 프로그램 칸이
    /// 비면 폴더다(2026-11-26). 칸 이름은 홈 이름이다 — 회사 응답의 칸 이름이 다르면 이 파일의 글자만 고친다.
    /// </summary>
    public sealed class MenuEntity : TableEntity
    {
        public readonly Field MenuId = Field("MENU_ID");
        public readonly Field MenuNm = Field("MENU_NM").Caption("Menu");
        public readonly Field ParentMenuId = Field("PARENT_MENU_ID");
        public readonly Field SortNo = CommonColumns.SortNo();
        public readonly Field FormNm = Field("FORM_NM").Caption("Form");
        public readonly Field DllNm = Field("DLL_NM").Caption("Program File");

        public MenuEntity()
        {
            this.KeyFields = Fields(this.MenuId);
            this.Seal();
        }
    }
}
