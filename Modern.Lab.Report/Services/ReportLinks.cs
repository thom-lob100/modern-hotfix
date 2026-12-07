using System;
using System.Windows.Forms;
using Modern.Lab.Hosting.Messaging;

namespace Modern.Lab.Report.Services
{
    public static class ReportLinks
    {
        public static Action<IWin32Window, string> LotManagement { get; set; }

        public static Action<IWin32Window, string> LotHistory { get; set; }

        public static Action<IWin32Window, string> LotEquipment { get; set; }

        public static Action<IWin32Window, string> DurableInfo { get; set; }

        public static Action<IWin32Window, string> TransportHistory { get; set; }

        public static Action<IWin32Window, string, RequestParameters> RequestFlow { get; set; }

        public static Action<IWin32Window, string, RequestParameters> RequestReport { get; set; }
    }
}
