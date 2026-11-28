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
using Modern.Lab.WinForms.Controls.Display;

namespace Modern.Lab.Samples
{
    public partial class EquipmentJobDialogForm : ModernFormBase
    {
        private const string waferChannel = "jobWafers";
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

        protected override void OnLoad(EventArgs e)
        {
            if (this.SelectWafers && !IsDesignTime() && !this.DesignMode)
            {
                this.ClientSize = new System.Drawing.Size(this.ClientSize.Width, this.ClientSize.Height * 6 / 5);
            }

            base.OnLoad(e);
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
            this.fieldSource.DefineFields(this.options.SourceFields ?? DefaultSourceFields());
            this.fieldSource.SetRow(this.options.Source);
            this.txtRemark.Text = this.options.DefaultDescription ?? string.Empty;

            if (!this.SelectWafers)
            {
                this.waferCard.Visible = false;
                this.lblScope.Visible = false;
                this.ClientSize = new System.Drawing.Size(this.ClientSize.Width,
                        this.sourceCard.Height + this.inputPanel.Height + this.buttonPanel.Height + this.Padding.Vertical);
                return;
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
                this.lblScope.Text = "The list could not be loaded. Close and try again.";
                this.railWafers.EmptyText = this.lblScope.Text;
                return;
            }

            this.BindWafers(outcome.Value);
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
                this.lblScope.Text = "Nothing is listed for this lot.";
                this.RefreshSelection();
                return;
            }

            if (wafers == null || !wafers.Columns.Contains(Schemas.Wafer.WfId.Name))
            {
                this.lblScope.Text = "The list could not be read. Close and try again.";
                this.railWafers.EmptyText = this.lblScope.Text;
                this.railWafers.SetEntries(null);
                this.RefreshSelection();
                this.ShowErrorMessage("Lookup failed", this.lblScope.Text, wafers == null
                        ? "The list response has no table."
                        : "The list response has no " + Schemas.Wafer.WfId.Name + " column.");
                return;
            }

            HashSet<string> targets = this.options.CheckJobTargets ? JobTargetIds(wafers) : null;
            this.targetsUnconfirmed = targets != null && targets.Count == 0;
            bool lamella = IsLamella(lot, wafers);

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted)
                {
                    continue;
                }

                WaferRailEntry entry = WaferEntry(row, lamella);
                entry.Checked = targets == null || targets.Contains(Schemas.Wafer.WfId.Text(row));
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

            if (!wafers.Columns.Contains(Schemas.Wafer.JobTgtYn.Name))
            {
                return ids;
            }

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted || !Schemas.Wafer.JobTgtYn.Is(row, Schemas.Wafer.JobTgtYn.Y))
                {
                    continue;
                }

                string id = Schemas.Wafer.WfId.Text(row);

                if (id.Length > 0)
                {
                    ids.Add(id);
                }
            }

            return ids;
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
                this.lblScope.Text = this.ScopeText(ids.Count, total);
            }

            bool usable = this.ready && !this.closed && total > 0;
            this.syncingAll = true;

            try
            {
                this.chkAll.Enabled = usable;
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

            return this.targetsUnconfirmed ? "Check the targets to run — they could not be confirmed." : "Nothing selected";
        }

        private void OnAllCheckedChanged(object sender, EventArgs e)
        {
            if (this.syncingAll || !this.ready || this.closed)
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

            this.Description = this.txtRemark.Text.Trim();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            this.closed = true;
            this.ready = false;
            this.InvalidateChannel(waferChannel);
        }
    }
}
