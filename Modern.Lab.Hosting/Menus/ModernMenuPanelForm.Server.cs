using System.Data;

namespace Modern.Lab.Hosting.Menus
{
    public partial class ModernMenuPanelForm
    {
        // MENU_ID
        // MENU_NM
        // PARENT_MENU_ID
        // SORT_NO
        // FORM_NM
        // DLL_NM
        private DataTable GetMenus()
        {
            return this.RequestFields("GetMenuList").Table;
        }
    }
}
