using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Hosting;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Controls.Input;

namespace Modern.Lab.Report
{
    public partial class LabFrontDetailDialogForm : ModernFormBase
    {
        private const int RequestButtonHeight = 30;
        private const int RequestButtonWidth = 96;
        private const int AddedButtonWidth = 150;
        private const int RequestButtonGap = 8;
        private const int RequestRowGap = 4;
        private const int RequestRowLimit = 2;
        private const int HeadLineHeight = 44;
        private const int HeadItemTop = 3;
        private const int HeadGap = 16;
        private const string Separator = " · ";

        private readonly List<ModernButton> requestButtons = new List<ModernButton>();
        private List<DataRow> received = new List<DataRow>();
        private RequestFlowRows.LotFlow lot;
        private RequestFlowRows.RequestFlow flow;
        private DateTime asOf = DateTime.Now;
        private string serial = string.Empty;
        private bool arrangingHead;
        private bool opened;
        private bool fillingList;

        public LabFrontDetailDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.gridLines.AllowSorting = false;
            this.gridLines.Look = GridLook.List;
            this.lblSameLot.Font = RequestFlowPaint.Text13;
            this.lblSameLot.ForeColor = RequestFlowPaint.Token("Brush.Trail.Updated");
            this.lblUpdated.Font = RequestFlowPaint.Text13;
            this.lblUpdated.ForeColor = RequestFlowPaint.Token("Brush.Trail.Updated");
        }

        internal static void ShowFor(IWin32Window owner, DataTable data, string reqSerialNo, DateTime asOf)
        {
            string request = reqSerialNo ?? string.Empty;

            if (data == null || request.Trim().Length == 0)
            {
                return;
            }

            using (LabFrontDetailDialogForm dialog = new LabFrontDetailDialogForm())
            {
                dialog.received = LabFrontRows.Counted(RequestFlowRows.LiveRows(data.Rows));
                dialog.asOf = asOf;
                dialog.serial = request;
                dialog.ShowDialog(owner);
            }
        }

        protected override void DeclareColumns()
        {
            this.gridLines.ConfigureColumns(LabFrontDetailRows.ListDefinitions());
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            this.ShowCurrentButton();
            this.gridLines.Select();
            this.AutoScrollPosition = Point.Empty;
            this.opened = true;
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode)
            {
                return;
            }

            this.lot = this.LotOf(this.serial);
            this.lblUpdated.Text = "Updated " + RequestFlowRows.TimeText(this.asOf);
            this.BuildRequestButtons();
            this.ShowRequest(this.serial);
        }

        private RequestFlowRows.LotFlow LotOf(string request)
        {
            foreach (RequestFlowRows.LotFlow candidate in RequestFlowRows.Lots(this.received, this.asOf))
            {
                foreach (RequestFlowRows.RequestFlow member in candidate.Requests)
                {
                    if (string.Equals(member.SerialNo, request, StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }

        private void BuildRequestButtons()
        {
            this.requestStrip.SuspendLayout();
            this.requestStrip.Controls.Clear();
            this.requestButtons.Clear();
            this.requestStrip.Controls.Add(this.lblSameLot);

            if (this.lot != null)
            {
                foreach (RequestFlowRows.RequestFlow member in this.lot.Requests)
                {
                    bool added = this.lot.IsAdded(member);
                    ModernButton button = new ModernButton();
                    button.Text = member.SerialNo.Trim() + (added ? "  " + RequestFlowRows.AddedText : string.Empty);
                    button.Tag = member.SerialNo;
                    button.Height = ScreenDpi.Scale(this, RequestButtonHeight);
                    button.Width = ScreenDpi.Scale(this, added ? AddedButtonWidth : RequestButtonWidth);
                    button.Margin = new Padding(0, 0, ScreenDpi.Scale(this, RequestButtonGap), ScreenDpi.Scale(this, RequestRowGap));
                    button.Click += this.OnRequestClick;
                    this.requestButtons.Add(button);
                    this.requestStrip.Controls.Add(button);
                }
            }

            this.requestStrip.ResumeLayout();
            this.ArrangeHead();
        }

        private void ArrangeHead()
        {
            if (this.arrangingHead || !this.headPanel.IsHandleCreated)
            {
                return;
            }

            this.arrangingHead = true;
            int line = ScreenDpi.Scale(this, HeadLineHeight);
            int top = ScreenDpi.Scale(this, HeadItemTop);
            int gap = ScreenDpi.Scale(this, HeadGap);
            int width = this.headPanel.ClientSize.Width;
            int title;

            using (Graphics graphics = this.headPanel.CreateGraphics())
            {
                title = (int)Math.Ceiling(LabFrontDetailSummary.TitleWidth(
                        graphics, this.headPanel, this.serial.Trim(), this.flow != null && this.flow.Scrapped));
            }

            int natural = 0;

            foreach (Control item in this.requestStrip.Controls)
            {
                natural += item.Width + item.Margin.Horizontal;
            }

            int height = line;
            this.lblUpdated.Location = new Point(width - this.lblUpdated.Width, top);

            if (natural <= width - title - this.lblUpdated.Width - (gap * 2))
            {
                this.requestStrip.AutoScroll = false;
                this.requestStrip.SetBounds(width - this.lblUpdated.Width - gap - natural, top, natural, line - top);
            }
            else
            {
                int row = 0;

                foreach (Control item in this.requestStrip.Controls)
                {
                    row = Math.Max(row, item.Height + item.Margin.Vertical);
                }

                int limit = row * RequestRowLimit;
                int rows = this.requestStrip.GetPreferredSize(new Size(width, 0)).Height;
                this.requestStrip.AutoScroll = rows > limit;
                this.requestStrip.SetBounds(0, line, width, Math.Min(rows, limit));
                height = line + Math.Min(rows, limit) + top;
                this.ShowCurrentButton();
            }

            if (this.headPanel.Height != height)
            {
                this.headPanel.Height = height;
            }

            this.arrangingHead = false;
        }

        private void ShowCurrentButton()
        {
            if (!this.requestStrip.AutoScroll)
            {
                return;
            }

            this.requestStrip.PerformLayout();

            foreach (ModernButton button in this.requestButtons)
            {
                if (string.Equals(button.Tag as string, this.serial, StringComparison.Ordinal))
                {
                    this.requestStrip.ScrollControlIntoView(button);
                }
            }
        }

        private void OnHeadResize(object sender, EventArgs e)
        {
            this.ArrangeHead();
            this.headPanel.Invalidate();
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
            this.fillingList = true;
            this.FillRequest(request);
            this.fillingList = false;
        }

        private void FillRequest(string request)
        {
            this.serial = request;
            this.flow = null;

            if (this.lot != null)
            {
                foreach (RequestFlowRows.RequestFlow member in this.lot.Requests)
                {
                    if (string.Equals(member.SerialNo, request, StringComparison.Ordinal))
                    {
                        this.flow = member;
                    }
                }
            }

            foreach (ModernButton button in this.requestButtons)
            {
                button.Kind = string.Equals(button.Tag as string, request, StringComparison.Ordinal) ? ButtonKind.Primary : ButtonKind.Secondary;
            }

            this.ArrangeHead();
            this.headPanel.Invalidate();

            if (this.flow == null)
            {
                this.summary.SetDetail(null);
                this.gridLines.DataSource = null;
                this.linePanel.SetLine(null);
                return;
            }

            LabFrontDetailRows.Detail detail = LabFrontDetailRows.DetailOf(this.flow, this.asOf);
            this.summary.SetDetail(detail);
            this.gridLines.StatusCountFormat = "{0:N0}" + (this.flow.Rows.Count == 1 ? " row" : " rows") + Separator
                    + Counted(detail.Wafers, "wafer") + Separator + Counted(detail.Chips, "chip") + Separator
                    + Counted(detail.Lamellas, "lamella");
            this.gridLines.DataSource = LabFrontDetailRows.BuildList(this.flow);
            this.gridLines.SelectedIndex = 0;
            this.ShowLine(0);
        }

        private void ShowLine(int index)
        {
            bool known = this.flow != null && index >= 0 && index < this.flow.Rows.Count;
            this.linePanel.SetLine(known ? LabFrontDetailRows.LineOf(this.flow, index, this.asOf) : null);
        }

        private void OnLineSelected(object sender, EventArgs e)
        {
            this.ShowLine(this.gridLines.SelectedIndex);

            if (this.opened && !this.fillingList)
            {
                this.FollowList();
            }
        }

        private void FollowList()
        {
            if (!this.VerticalScroll.Visible || this.gridLines.Parent == null)
            {
                return;
            }

            Rectangle list = this.RectangleToClient(this.gridLines.Parent.RectangleToScreen(this.gridLines.Bounds));
            int visible = this.ClientRectangle.Height;

            if (list.Height > visible)
            {
                return;
            }

            int shift = list.Top < 0 ? list.Top : Math.Max(0, list.Bottom - visible);

            if (shift != 0)
            {
                Point at = this.AutoScrollPosition;
                this.AutoScrollPosition = new Point(-at.X, shift - at.Y);
            }
        }

        private void OnHeadPaint(object sender, PaintEventArgs e)
        {
            LabFrontDetailSummary.PaintTitle(e.Graphics, this.headPanel, this.serial.Trim(), this.flow != null && this.flow.Scrapped);
        }

        private void OnLegendPaint(object sender, PaintEventArgs e)
        {
            LabFrontDetailSummary.PaintLegend(e.Graphics, this.buttonPanel, this.btnClose.Left);
        }

        private void OnPaintedPanelResize(object sender, EventArgs e)
        {
            Control panel = sender as Control;

            if (panel != null)
            {
                panel.Invalidate();
            }
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private static string Counted(int count, string noun)
        {
            return count.ToString("N0", CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s");
        }
    }
}
