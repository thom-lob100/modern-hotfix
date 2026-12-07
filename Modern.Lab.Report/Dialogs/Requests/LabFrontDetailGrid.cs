using System.Windows.Forms;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    internal sealed class LabFrontDetailGrid : ModernDataGrid
    {
        private const int ContextMenuMessage = 0x007B;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == ContextMenuMessage)
            {
                return;
            }

            base.WndProc(ref m);
        }
    }
}
