using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Controls.Input;

namespace Modern.Lab.Report
{
    public partial class RequestFlowBranchDialogForm : ModernFormBase
    {
        private readonly List<ModernButton> requestButtons = new List<ModernButton>();
        private List<DataRow> received = new List<DataRow>();
        private List<RequestFlowRows.RequestFlow> lotRequests = new List<RequestFlowRows.RequestFlow>();
        private DateTime asOf = DateTime.Now;
        private string serial = string.Empty;

        public RequestFlowBranchDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
        }

        internal static void ShowFor(IWin32Window owner, DataTable data, string reqSerialNo, DateTime asOf)
        {
            string request = reqSerialNo ?? string.Empty;

            if (data == null || request.Trim().Length == 0)
            {
                return;
            }

            using (RequestFlowBranchDialogForm dialog = new RequestFlowBranchDialogForm())
            {
                dialog.received = RequestFlowRows.LiveRows(data.Rows);
                dialog.asOf = asOf;
                dialog.serial = request;
                dialog.ShowDialog(owner);
            }
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode)
            {
                return;
            }

            this.lotRequests = this.LotOf(this.serial);
            this.BuildRequestButtons();
            this.ShowRequest(this.serial);
        }

        private List<RequestFlowRows.RequestFlow> LotOf(string request)
        {
            foreach (RequestFlowRows.LotFlow lot in RequestFlowRows.Lots(this.received, this.asOf))
            {
                foreach (RequestFlowRows.RequestFlow flow in lot.Requests)
                {
                    if (string.Equals(flow.SerialNo, request, StringComparison.Ordinal))
                    {
                        return lot.Requests;
                    }
                }
            }

            return new List<RequestFlowRows.RequestFlow>();
        }

        private void BuildRequestButtons()
        {
            this.requestStrip.Controls.Clear();
            this.requestButtons.Clear();
            string lotId = this.lotRequests.Count > 0 ? Schemas.RequestReport.LotId.Text(this.lotRequests[0].Rows[0]) : string.Empty;
            this.lotLabel.Text = lotId.Length > 0 ? lotId : "No Lot Id";
            this.requestStrip.Controls.Add(this.lotLabel);

            for (int index = 0; index < this.lotRequests.Count; index++)
            {
                RequestFlowRows.RequestFlow flow = this.lotRequests[index];
                ModernButton button = new ModernButton();
                button.Text = flow.SerialNo + (index > 0 && lotId.Length > 0 ? "  Added" : string.Empty)
                        + "  ·  " + flow.Rows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sub serials";
                button.Tag = flow.SerialNo;
                button.Height = ScreenDpi.Scale(this, 30);
                button.Width = ScreenDpi.Scale(this, 220);
                button.Margin = new Padding(0, 0, ScreenDpi.Scale(this, 8), 0);
                button.Click += this.OnRequestClick;
                this.requestButtons.Add(button);
                this.requestStrip.Controls.Add(button);
            }
        }

        private void OnRequestClick(object sender, EventArgs e)
        {
            ModernButton button = sender as ModernButton;

            if (button != null)
            {
                this.ShowRequest(button.Tag as string ?? string.Empty);
            }
        }

        private void ShowRequest(string request)
        {
            this.serial = request;
            List<DataRow> rows = this.received.FindAll(delegate (DataRow row)
            {
                return string.Equals(RequestFlowRows.SerialKey(row), request, StringComparison.Ordinal);
            });

            foreach (ModernButton button in this.requestButtons)
            {
                button.Kind = string.Equals(button.Tag as string, request, StringComparison.Ordinal) ? ButtonKind.Primary : ButtonKind.Secondary;
            }

            this.Text = "Request " + request.Trim();
            this.logisticsLabel.Text = Logistics(rows);
            this.branchView.SetRequest(rows, this.asOf);
        }

        private static string Logistics(List<DataRow> rows)
        {
            string[] names = { "Request", "Sent", "Arrived", "Accept", "Created" };
            Modern.Lab.WinForms.Controls.Data.Field[] dates = RequestFlowRows.Dates();
            List<string> parts = new List<string>();

            for (int index = 0; index < dates.Length; index++)
            {
                DateTime? time = RequestFlowRows.FirstTime(rows, dates[index]);
                parts.Add(names[index] + " " + (time.HasValue ? RequestFlowRows.TimeText(time) : "–"));
            }

            return string.Join("   ›   ", parts.ToArray());
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
