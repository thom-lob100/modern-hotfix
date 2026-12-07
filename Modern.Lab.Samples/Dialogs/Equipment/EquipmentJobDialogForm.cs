using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Data;
using Modern.Lab.Hosting;
using Modern.Lab.Samples.Services;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Display;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Samples
{
    public partial class EquipmentJobDialogForm : ModernFormBase
    {
        private const string waferChannel = "jobWafers";
        private const int summaryRowHeight = 42;
        private const int listRowHeight = 54;
        private const string targetsUnconfirmedReason = "The job targets could not be confirmed.";
        private const string scopeRetryText = "Close and try again.";
        private static readonly char[] lineBreaks = { '\r', '\n', '\v', '\f', '\u0085', '\u2028', '\u2029' };
        private readonly EquipmentJobDialogOptions options;
        private readonly List<WaferRailEntry> waferEntries = new List<WaferRailEntry>();
        private readonly List<string> waferIds = new List<string>();
        private bool ready;
        private bool closed;
        private bool syncingAll;
        private bool targetsUnconfirmed;

        public EquipmentJobDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.WfIds = string.Empty;
        }

        public EquipmentJobDialogForm(EquipmentJobDialogOptions options) : this()
        {
            this.options = options ?? throw new ArgumentNullException(nameof(options));
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Description { get; private set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string WfIds { get; private set; }

        private bool SelectWafers
        {
            get { return this.options != null && this.options.SelectWafers; }
        }

        private bool ViewOnly
        {
            get { return this.SelectWafers && this.options.CheckJobTargets; }
        }

        protected override void OnLoad(EventArgs e)
        {
            if (this.options != null && !IsDesignTime() && !this.DesignMode)
            {
                this.FitSummaryCard();

                if (this.SelectWafers)
                {
                    this.ClientSize = new System.Drawing.Size(this.ClientSize.Width, this.ClientSize.Height * 6 / 5);
                }
                else
                {
                    this.waferCard.Visible = false;
                    this.lblScope.Visible = false;
                    this.ClientSize = new System.Drawing.Size(this.ClientSize.Width, this.MinimumClientHeight());
                }

                this.MinimumSize = new System.Drawing.Size(
                        SystemInformation.MinimumWindowSize.Width,
                        this.SizeFromClientSize(new System.Drawing.Size(this.ClientSize.Width, this.MinimumClientHeight())).Height);
            }

            base.OnLoad(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (this.AutoScroll && this.fieldSource.TabStop && !this.closed)
            {
                this.fieldSource.Focus();
                this.AutoScrollPosition = System.Drawing.Point.Empty;
            }
        }

        private async void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode || this.options == null)
            {
                return;
            }

            this.Text = this.options.Title ?? this.Text;
            this.btnOk.Text = this.options.OkText ?? this.btnOk.Text;
            this.btnOk.TopLabel = this.options.OkTopLabel ?? string.Empty;
            this.sourceCard.Text = this.options.SourceCaption ?? this.Text;
            this.txtRemark.Text = SingleLine(this.options.DefaultDescription);

            if (this.AutoScroll)
            {
                this.AutoScrollMinSize = new System.Drawing.Size(
                        this.AutoScrollMinSize.Width, this.MinimumClientHeight() - this.buttonPanel.Height);
                this.fieldSource.TabStop = true;
                this.fieldSource.Enter += this.OnSummaryEnter;
                this.fieldSource.Leave += this.OnSummaryLeave;
                this.fieldSource.KeyDown += this.OnSummaryKeyDown;
                this.fieldSource.Paint += this.OnSummaryPaint;
            }

            if (!this.SelectWafers)
            {
                return;
            }

            if (this.ViewOnly)
            {
                this.railWafers.CheckOnClick = false;
                this.railWafers.RunningText = string.Empty;
                this.chkAll.Visible = false;
                this.gapAll.Visible = false;
            }

            this.lblScope.Text = "Loading the list…";
            this.RefreshSelection();
            DataRow source = this.options.Source;
            LoadOutcome<DataTable> outcome = await this.FetchAsync(waferChannel, () => this.GetWafers(source));

            if (!outcome.IsCurrent || this.closed || this.IsDisposed)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.railWafers.EmptyText = this.SetScopeText("The list could not be loaded.", scopeRetryText);
                return;
            }

            this.BindWafers(outcome.Value);
        }

        private void FitSummaryCard()
        {
            this.fieldSource.DefineFields(this.options.SourceFields ?? DefaultSourceFields());
            this.fieldSource.SetRow(this.options.Source);
            int wanted = this.fieldSource.RowCount * ScreenDpi.Scale(this, summaryRowHeight) + this.sourceCard.Padding.Vertical;
            this.sourceCard.Height = Math.Max(this.sourceCard.Height, wanted);
        }

        private int MinimumClientHeight()
        {
            int allBox = this.ViewOnly ? 0 : this.chkAll.Height + this.gapAll.Height;
            int oneListRow = this.SelectWafers
                    ? this.waferCard.Padding.Vertical + allBox + ScreenDpi.Scale(this, listRowHeight)
                    : 0;
            return this.Padding.Vertical + this.sourceCard.Height + this.inputPanel.Height + oneListRow + this.buttonPanel.Height;
        }

        private static string SingleLine(string text)
        {
            string line = (text ?? string.Empty).Replace("\r\n", " ");

            foreach (char lineBreak in lineBreaks)
            {
                line = line.Replace(lineBreak, ' ');
            }

            return line;
        }

        internal static ModernFieldDefinition[] DefaultSourceFields()
        {
            return new ModernFieldDefinition[]
            {
                CardFields.Of(Schemas.EquipmentPriority.EqpId),
                CardFields.Of(Schemas.EquipmentPriority.CommStatTyp),
                CardFields.Of(Schemas.LotPriority.PortNm).Caption("Port"),
                CardFields.Of(Schemas.LotPriority.GoalPortNm).Caption("Goal Port"),
                CardFields.Of(Schemas.LotPriority.LotId),
                CardFields.Of(Schemas.LotPriority.DurableId).Caption("Durable Id"),
                CardFields.Of(Schemas.LotPriority.GoalDurableId).Caption("Goal Durable Id"),
                CardFields.Of(Schemas.DurablePriority.DurableTyp).Caption("Goal Durable Type"),
                CardFields.Of(Schemas.LotPriority.LastEventCd)
            };
        }

        private void BindWafers(DataTable wafers)
        {
            DataRow lot = this.options.Target == null ? null : this.options.Target.Lot;
            this.waferCard.Text = WaferCardCaption(lot, wafers);
            this.ready = false;
            this.waferEntries.Clear();
            this.waferIds.Clear();

            if (wafers != null && wafers.Rows.Count == 0)
            {
                this.railWafers.EmptyText = "Nothing is listed for this lot.";
                this.railWafers.SetEntries(null);
                this.SetScopeText(
                        this.ViewOnly ? targetsUnconfirmedReason : "Nothing is listed for this lot.",
                        this.ViewOnly ? scopeRetryText : string.Empty);
                this.RefreshSelection();
                return;
            }

            if (wafers == null || !wafers.Columns.Contains(Schemas.Wafer.WfId.Name))
            {
                string message = this.SetScopeText("The list could not be read.", scopeRetryText);
                this.railWafers.EmptyText = message;
                this.railWafers.SetEntries(null);
                this.RefreshSelection();
                this.ShowErrorMessage("Lookup failed", message, wafers == null
                        ? "The list response has no table."
                        : "The list response has no " + Schemas.Wafer.WfId.Name + " column.");
                return;
            }

            HashSet<string> targets = this.options.CheckJobTargets ? JobTargetIds(wafers) : PrepTargetIds(wafers);
            this.targetsUnconfirmed = this.options.CheckJobTargets && targets.Count == 0;
            bool lamella = IsLamella(lot, wafers);

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted)
                {
                    continue;
                }

                WaferRailEntry entry = WaferEntry(row, lamella);
                entry.Checked = targets == null || targets.Contains(Schemas.Wafer.WfId.Text(row));

                if (this.ViewOnly && !this.targetsUnconfirmed)
                {
                    entry.State = entry.Checked ? WaferRailState.Target : WaferRailState.Excluded;
                }

                this.waferEntries.Add(entry);
                this.waferIds.Add(TableHelper.CellText(row, Schemas.Wafer.WfId.Name).Trim());
            }

            this.railWafers.NodeShape = LotWaferDialogForm.ShapeOf(KindOf(lot, wafers));
            this.railWafers.SetEntries(this.waferEntries);
            this.ready = true;
            this.RefreshSelection();
        }

        private static HashSet<string> JobTargetIds(DataTable wafers)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted || !Schemas.Wafer.InJob(row))
                {
                    continue;
                }

                string id = Schemas.Wafer.WfId.Text(row);

                if (id.Length == 0)
                {
                    ids.Clear();
                    return ids;
                }

                ids.Add(id);
            }

            return ids;
        }

        private static HashSet<string> PrepTargetIds(DataTable wafers)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            bool marked = false;

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted || !Schemas.Wafer.JobTgtYn.Is(row, Schemas.Wafer.JobTgtYn.Y))
                {
                    continue;
                }

                marked = true;
                string id = Schemas.Wafer.WfId.Text(row);

                if (id.Length > 0)
                {
                    ids.Add(id);
                }
            }

            return marked ? ids : null;
        }

        private List<string> CheckedWfIds(out int total)
        {
            List<string> ids = new List<string>();
            total = this.waferEntries.Count;

            for (int index = 0; index < this.waferEntries.Count; index++)
            {
                if (this.waferEntries[index].Checked && this.waferIds[index].Length > 0)
                {
                    ids.Add(this.waferIds[index]);
                }
            }

            return ids;
        }

        private int CheckedRowCount()
        {
            int count = 0;

            foreach (WaferRailEntry entry in this.waferEntries)
            {
                if (entry.Checked)
                {
                    count++;
                }
            }

            return count;
        }

        private void RefreshSelection()
        {
            if (!this.SelectWafers)
            {
                return;
            }

            int total;
            List<string> ids = this.CheckedWfIds(out total);

            if (this.ready)
            {
                this.SetScopeText(
                        this.targetsUnconfirmed ? targetsUnconfirmedReason : this.ScopeText(ids.Count, total),
                        this.targetsUnconfirmed ? scopeRetryText : string.Empty);
            }

            bool usable = this.ready && !this.closed && total > 0;
            this.syncingAll = true;

            try
            {
                this.chkAll.Enabled = usable && !this.ViewOnly;
                this.chkAll.Checked = usable && this.CheckedRowCount() == total;
            }
            finally
            {
                this.syncingAll = false;
            }

            this.btnOk.Enabled = usable && ids.Count > 0;
        }

        private string ScopeText(int selected, int total)
        {
            if (selected == total)
            {
                return "Whole lot — all " + total + " selected";
            }

            if (selected > 0)
            {
                return "Partial — " + selected + " of " + total + " selected";
            }

            return "Nothing selected";
        }

        private string SetScopeText(string message, string nextStep = "")
        {
            string fullText = nextStep.Length == 0 ? message : message + " " + nextStep;
            this.lblScope.AccessibleName = fullText;
            this.lblScope.TopLabel = string.Empty;
            this.lblScope.Text = fullText;

            if (nextStep.Length > 0 && this.lblScope.MeasureTextWidth() > this.lblScope.Width)
            {
                this.lblScope.TopLabel = message;
                this.lblScope.Text = nextStep;
            }

            return fullText;
        }

        private void OnAllCheckedChanged(object sender, EventArgs e)
        {
            if (this.syncingAll || !this.ready || this.closed || this.ViewOnly)
            {
                return;
            }

            if (this.chkAll.Checked)
            {
                this.railWafers.CheckAll();
            }
            else
            {
                this.railWafers.UncheckAll();
            }

            this.RefreshSelection();
        }

        private void OnWaferCheckedChanged(object sender, EventArgs e)
        {
            if (!this.closed && !this.IsDisposed)
            {
                this.RefreshSelection();
            }
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            if (this.options == null)
            {
                return;
            }

            if (this.SelectWafers)
            {
                this.RefreshSelection();
            }

            if (!this.btnOk.Enabled)
            {
                return;
            }

            if (this.SelectWafers)
            {
                int total;
                List<string> ids = this.CheckedWfIds(out total);
                this.WfIds = ids.Count == total ? string.Empty : string.Join(",", ids.ToArray());
            }

            this.Description = SingleLine(this.txtRemark.Text).Trim();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void OnSummaryEnter(object sender, EventArgs e)
        {
            this.AutoScrollPosition = System.Drawing.Point.Empty;
            this.fieldSource.Invalidate();
            this.BeginInvoke(new Action(this.ScrollSummaryToTop));
        }

        private void ScrollSummaryToTop()
        {
            if (!this.IsDisposed && this.fieldSource.Focused)
            {
                this.AutoScrollPosition = System.Drawing.Point.Empty;
            }
        }

        private void OnSummaryLeave(object sender, EventArgs e)
        {
            this.fieldSource.Invalidate();
        }

        private void OnSummaryKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.PageUp && e.KeyCode != Keys.PageDown)
            {
                return;
            }

            int page = Math.Max(1, this.ClientSize.Height - this.buttonPanel.Height);
            int top = -this.AutoScrollPosition.Y + (e.KeyCode == Keys.PageDown ? page : -page);
            this.AutoScrollPosition = new System.Drawing.Point(-this.AutoScrollPosition.X, Math.Max(0, top));
            e.Handled = true;
        }

        private void OnSummaryPaint(object sender, PaintEventArgs e)
        {
            if (!this.fieldSource.Focused)
            {
                return;
            }

            int thickness = Math.Max(1, ScreenDpi.Scale(this, 2));
            System.Drawing.Color accent = ModernTokenColors.Get("Brush.Accent", ModernTheme.Accent);

            using (System.Drawing.Pen pen = new System.Drawing.Pen(ModernTokenColors.Get("Brush.FocusBorder", accent), thickness))
            {
                pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                e.Graphics.DrawRectangle(pen, 0, 0, this.fieldSource.Width - 1, this.fieldSource.Height - 1);
            }
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            this.closed = true;
            this.ready = false;
            this.InvalidateChannel(waferChannel);
        }
    }
}
