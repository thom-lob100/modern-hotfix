using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Samples
{
    public partial class LotWaferDialogForm : ModernFormBase
    {
        private const string waferChannel = "lotWafers";
        private const string stateChannel = "lotWaferState";
        private const int visibleRows = 8;
        private const int minClientWidth = 340;
        private const int maxClientWidth = 520;
        private const int emptyListHeight = 432;
        private const int listSpare = 4;
        private const int textSpare = 6;
        private readonly DataRow lot;
        private readonly string eqpGrpId;
        private DataRow stateRow;
        private bool closed;
        private bool noteShown;

        public LotWaferDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.eqpGrpId = string.Empty;
        }

        public LotWaferDialogForm(DataRow lot) : this(lot, string.Empty)
        {
        }

        public LotWaferDialogForm(DataRow lot, string eqpGrpId) : this()
        {
            if (lot == null)
            {
                throw new ArgumentNullException(nameof(lot));
            }

            DataTable copy = lot.Table.Clone();
            copy.Rows.Add(lot.ItemArray);
            this.lot = copy.Rows[0];
            this.stateRow = this.lot;
            this.eqpGrpId = eqpGrpId ?? string.Empty;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public DataTable Wafers { get; private set; }

        internal static void ShowFor(IWin32Window owner, DataRow lot, string eqpGrpId)
        {
            if (lot == null || Schemas.LotPriority.LotId.Text(lot).Length == 0)
            {
                return;
            }

            using (LotWaferDialogForm dialog = new LotWaferDialogForm(lot, eqpGrpId))
            {
                dialog.ShowDialog(owner);
            }
        }

        private string LotId
        {
            get { return this.lot == null ? string.Empty : Schemas.LotPriority.LotId.Text(this.lot); }
        }

        private string Kind
        {
            get { return this.lot == null ? string.Empty : Schemas.LotPriority.SubProdTyp.Text(this.lot); }
        }

        private bool Running
        {
            get { return this.stateRow != null && Schemas.LotPriority.LastEventCd.Is(this.stateRow, Schemas.LotPriority.LastEventCd.JobStart); }
        }

        private bool HasJob
        {
            get
            {
                return this.Running
                        || (this.stateRow != null && (Schemas.LotPriority.LastEventCd.Is(this.stateRow, Schemas.LotPriority.LastEventCd.JobPrep)
                                || Schemas.LotPriority.LastEventCd.Is(this.stateRow, Schemas.LotPriority.LastEventCd.Reserved)));
            }
        }

        private async void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode || this.lot == null)
            {
                return;
            }

            this.Text = KindCaption(this.Kind) + " List — " + this.LotId;
            this.lblLotId.Text = this.LotId;
            this.lblKind.Text = KindCaption(this.Kind) + " Lot";
            this.railWafers.NodeShape = ShapeOf(this.Kind);
            this.railWafers.EmptyText = "Loading the list…";
            this.railWafers.SetEntries(null);
            this.ApplyState();
            this.FitWindow();

            DataRow source = this.lot;
            Task<LoadOutcome<DataTable>> stateTask = this.FetchAsync(stateChannel, this.JobLotFetch(source), true);
            LoadOutcome<DataTable> outcome = await this.FetchAsync(waferChannel, () => this.GetWafers(source));

            if (!outcome.IsCurrent || this.closed || this.IsDisposed)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.railWafers.EmptyText = "The list could not be loaded. Close and try again.";
            }

            LoadOutcome<DataTable> state = await stateTask;

            if (this.closed || this.IsDisposed)
            {
                return;
            }

            this.TakeState(state);

            if (outcome.Failure == null)
            {
                this.BindWafers(outcome.Value);
            }
        }

        private Func<DataTable> JobLotFetch(DataRow source)
        {
            if (this.eqpGrpId.Length == 0)
            {
                return () => this.GetJobLot(source);
            }

            RequestParameters parameters = RequestParameters.Of(Schemas.EquipmentPriority.EqpGrpId, this.eqpGrpId);
            return () => this.GetGroupJobLot(source, parameters);
        }

        private void TakeState(LoadOutcome<DataTable> state)
        {
            if (state.IsCurrent && state.Failure == null)
            {
                this.ReadState(state.Value);
            }
        }

        private void ReadState(DataTable lots)
        {
            if (lots == null)
            {
                return;
            }

            if (lots.Rows.Count > 0
                    && (!lots.Columns.Contains(Schemas.LotPriority.LotId.Name)
                            || !lots.Columns.Contains(Schemas.LotPriority.LastEventCd.Name)))
            {
                return;
            }

            this.stateRow = LotRowOf(lots, this.LotId);
            this.ApplyState();
        }

        private void ApplyState()
        {
            this.badgeJob.Visible = this.HasJob;
            this.badgeJob.Text = this.HasJob ? Schemas.LotPriority.LastEventCd.Text(this.stateRow) : string.Empty;
            this.badgeJob.Spinning = this.Running;
        }

        private static DataRow LotRowOf(DataTable lots, string lotId)
        {
            foreach (DataRow row in lots.Rows)
            {
                if (row.RowState != DataRowState.Deleted && Schemas.LotPriority.LotId.Text(row) == lotId)
                {
                    return row;
                }
            }

            return null;
        }

        internal void BindWafers(DataTable wafers)
        {
            this.FillRail(wafers);
            this.FitWindow();
        }

        private void FitWindow()
        {
            if (!this.IsHandleCreated || this.WindowState != FormWindowState.Normal)
            {
                return;
            }

            Rectangle area = Screen.FromControl(this).WorkingArea;
            int frameWidth = this.Width - this.ClientSize.Width;
            int frameHeight = this.Height - this.ClientSize.Height;
            int maxWidth = Math.Min(ScreenDpi.Scale(this, maxClientWidth), area.Width - frameWidth);
            int maxHeight = area.Height - frameHeight;
            int spare = ScreenDpi.Scale(this, listSpare);
            int chrome = this.Padding.Vertical + this.card.Padding.Vertical + this.headerPanel.Height + this.gapCard.Height
                    + this.buttonPanel.Height + (this.noteShown ? this.lblNote.Height : 0) + spare;
            Size list = this.railWafers.GetListSize(visibleRows, Math.Max(1, maxHeight - chrome));
            int listHeight = list.Height > 0 ? list.Height : ScreenDpi.Scale(this, emptyListHeight);

            int inner = this.Padding.Horizontal + this.card.Padding.Horizontal;
            int width = Math.Max(ScreenDpi.Scale(this, minClientWidth), list.Width + inner);
            width = Math.Max(width, this.HeaderWidth() + inner);

            if (this.noteShown)
            {
                width = Math.Max(width, this.lblNote.MeasureTextWidth() + this.Padding.Horizontal + ScreenDpi.Scale(this, textSpare));
            }

            Size wanted = new Size(Math.Min(width, maxWidth), Math.Min(chrome + listHeight, maxHeight));

            if (wanted != this.ClientSize)
            {
                Point center = new Point(this.Left + (this.Width / 2), this.Top + (this.Height / 2));
                this.ClientSize = wanted;
                int left = Math.Max(area.Left, Math.Min(center.X - (this.Width / 2), area.Right - this.Width));
                int top = Math.Max(area.Top, Math.Min(center.Y - (this.Height / 2), area.Bottom - this.Height));
                this.Location = new Point(left, top);
            }

            bool cut = this.lblLotId.MeasureTextWidth() > this.lblLotId.Width;
            this.tipLotId.SetToolTip(this.lblLotId, cut ? this.LotId : string.Empty);
        }

        private int HeaderWidth()
        {
            int[] columns = this.headerPanel.GetColumnWidths();
            int side = columns.Length > 1 ? columns[1] : 0;
            int text = Math.Max(this.lblLotId.MeasureTextWidth(), this.lblKind.MeasureTextWidth());
            return text + this.lblLotId.Margin.Horizontal + ScreenDpi.Scale(this, textSpare) + side;
        }

        private void FillRail(DataTable wafers)
        {
            this.Wafers = wafers;
            this.ShowNote(string.Empty);

            if (wafers != null && wafers.Rows.Count == 0)
            {
                this.railWafers.EmptyText = "Nothing is listed for this lot.";
                this.railWafers.SetEntries(null);
                this.lblCount.Text = "0";
                return;
            }

            if (wafers == null || !wafers.Columns.Contains(Schemas.Wafer.WfId.Name))
            {
                this.railWafers.EmptyText = "The list could not be read. Close and try again.";
                this.railWafers.SetEntries(null);
                this.ShowErrorMessage("Lookup failed", "The list could not be read.", wafers == null
                        ? "The list response has no table."
                        : "The list response has no " + Schemas.Wafer.WfId.Name + " column.");
                return;
            }

            bool targetsKnown = !this.HasJob || wafers.Columns.Contains(Schemas.Wafer.JobTgtYn.Name);
            bool targetsMatch = !this.HasJob || !targetsKnown || HasTarget(wafers);
            bool showTargets = targetsKnown && targetsMatch;
            bool lamella = this.Kind == Schemas.LotPriority.SubProdTyp.Lamella.Value;
            List<WaferRailEntry> entries = new List<WaferRailEntry>();
            int targets = 0;

            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState == DataRowState.Deleted)
                {
                    continue;
                }

                WaferRailEntry entry = RailEntry(row, lamella);
                entry.State = this.StateOf(row, showTargets);

                if (entry.State == WaferRailState.Target || entry.State == WaferRailState.Running)
                {
                    targets++;
                }

                entries.Add(entry);
            }

            this.railWafers.SetEntries(entries);
            this.lblCount.Text = this.HasJob && showTargets
                    ? targets + " / " + entries.Count
                    : entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);

            if (!targetsKnown)
            {
                this.ShowNote("The job targets could not be read.");
            }
            else if (!targetsMatch)
            {
                this.ShowNote("The job targets could not be confirmed. Close and open again.");
            }
        }

        internal static WaferRailEntry RailEntry(DataRow row, bool lamella)
        {
            WaferRailEntry entry = new WaferRailEntry();
            entry.Number = Schemas.Wafer.SlotNo.Text(row);
            entry.Title = Schemas.Wafer.WfId.Text(row);
            entry.Code = Schemas.Wafer.SampleNm.Text(row);
            entry.Text = Schemas.Wafer.RecipeNm.Text(row);
            entry.Tag = Schemas.Wafer.RemakeType.Text(row);
            entry.ToolTip = entry.Text.Length == 0 ? entry.Title : entry.Title + Environment.NewLine + entry.Text;

            if (lamella)
            {
                entry.SideTop = Schemas.JudgeResult.FingerId.Text(row);
                entry.SideBottom = Schemas.Wafer.FingerPosition.Text(row);
            }

            return entry;
        }

        private void ShowNote(string text)
        {
            this.noteShown = text.Length > 0;
            this.lblNote.Text = text;
            this.lblNote.Visible = this.noteShown;
        }

        private static bool HasTarget(DataTable wafers)
        {
            foreach (DataRow row in wafers.Rows)
            {
                if (row.RowState != DataRowState.Deleted && Schemas.Wafer.JobTgtYn.Is(row, Schemas.Wafer.JobTgtYn.Y))
                {
                    return true;
                }
            }

            return false;
        }

        private WaferRailState StateOf(DataRow row, bool showTargets)
        {
            if (!this.HasJob || !showTargets)
            {
                return WaferRailState.Plain;
            }

            if (!Schemas.Wafer.JobTgtYn.Is(row, Schemas.Wafer.JobTgtYn.Y))
            {
                return WaferRailState.Excluded;
            }

            return this.Running ? WaferRailState.Running : WaferRailState.Target;
        }

        private static string KindCaption(string kind)
        {
            if (kind == Schemas.LotPriority.SubProdTyp.Chip.Value)
            {
                return "Chip";
            }

            if (kind == Schemas.LotPriority.SubProdTyp.Lamella.Value)
            {
                return "Lamella";
            }

            return "Wafer";
        }

        internal static WaferRailShape ShapeOf(string kind)
        {
            if (kind == Schemas.LotPriority.SubProdTyp.Chip.Value)
            {
                return WaferRailShape.Square;
            }

            if (kind == Schemas.LotPriority.SubProdTyp.Lamella.Value)
            {
                return WaferRailShape.Bar;
            }

            return WaferRailShape.Circle;
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.Close();
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            this.closed = true;
            this.InvalidateChannel(waferChannel);
            this.InvalidateChannel(stateChannel);
        }
    }
}
