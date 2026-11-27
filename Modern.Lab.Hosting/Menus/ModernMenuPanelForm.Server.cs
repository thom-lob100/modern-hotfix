using System.Data;

namespace Modern.Lab.Hosting.Menus
{
    public partial class ModernMenuPanelForm
    {
        private DataTable GetMenus()
        {
            return this.RequestFields("GetMenuList").Table;
        }
    }
}
