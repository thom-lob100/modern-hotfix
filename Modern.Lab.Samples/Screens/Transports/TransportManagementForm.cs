using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.ResponseContracts;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Samples.Services;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Input;
using Modern.Lab.WinForms.Controls.Layout;
using Modern.Lab.WinForms.Controls.Selection;

namespace Modern.Lab.Samples
{

    public partial class TransportManagementForm : ModernFormBase
    {

        private const string channelCandidates = "candidates";
        private const string channelPickSearch = "pickSearch";
        private const string channelList = "list";
        private const string channelWafers = "wafers";
        private const string channelChips = "chips";
        private const string channelLamellas = "lamellas";
        private const string channelHistory = "history";
        private const string historyTitle = "Transport History";

        private readonly DependentCover contentCover;
        private readonly DependentCover historyCover;

        private DataTable transportData;
        private DataTable boundTransports;

        private static readonly string[] CandidateColumns =
        {
            Schemas.Transport.DurableId.Name, Schemas.Transport.LotId.Name, Schemas.Lot.ReqSerialNo.Name,
        };

        private bool searchReady;
        private bool listReady;
        private bool listBinding;
        private bool criteriaResetting;

        private DataTable candidateData;
        private bool candidateBinding;
        private readonly bool[] autoFilled = new bool[3];
        private string appliedPickerKey = "||";

        private string queryType = string.Empty;
        private string queryDurableId = string.Empty;
        private string queryLotId = string.Empty;
        private string querySerialNo = string.Empty;
        private string layoutType;
        private string shownDurableId = string.Empty;

        private static string DurationColor
        {
            get { return Modern.Lab.Theming.ModernTheme.IsDarkBased ? "#4DD0C2" : "#0F7B6C"; }
        }

        public TransportManagementForm()
        {
            this.InitializeComponent();
            SearchBandLayout.Attach(this.searchCard,
                    new SearchBandLayout.Field[]
                    {
                        SearchBandLayout.Pair(this.lblType, this.cboType),
                        SearchBandLayout.Pair(this.lblDurableId, this.cboDurableId),
                        SearchBandLayout.Pair(this.lblLotId, this.cboLotId),
                        SearchBandLayout.Pair(this.lblSerialNo, this.cboSerialNo),
                    },
                    new Control[] { this.btnReset, this.btnRefresh },
                    HorizontalAlignment.Right);

            this.contentCover = new DependentCover(this.contentBusy);
            this.historyCover = new DependentCover(this.historyBusy);

            this.InitializeModernForm(this.midPanel);
            this.RegisterRefreshShortcut(this.btnRefresh);

            this.DeferredResize = true;

            this.RegisterFindShortcut(this.gridTransports, this.gridHistory);

            this.menuTransport.Renderer = new Modern.Lab.WinForms.Rendering.ModernMenuRenderer();
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            this.cboType.DisplayMember = Schemas.Transport.DurableTyp.Name;
            this.cboType.ValueMember = Schemas.Transport.DurableTyp.Name;
            this.cboType.DataSource = TypeTable();
            this.cboType.SelectedIndex = -1;
            this.cboDurableId.DisplayMember = Schemas.Transport.DurableId.Name;
            this.cboDurableId.ValueMember = Schemas.Transport.DurableId.Name;
            this.cboLotId.DisplayMember = Schemas.Transport.LotId.Name;
            this.cboLotId.ValueMember = Schemas.Transport.LotId.Name;
            this.cboSerialNo.DisplayMember = Schemas.Lot.ReqSerialNo.Name;
            this.cboSerialNo.ValueMember = Schemas.Lot.ReqSerialNo.Name;
            this.WatchCandidateText(this.cboDurableId, this.OnDurableIdTextChanged);
            this.WatchCandidateText(this.cboLotId, this.OnLotIdTextChanged);
            this.WatchCandidateText(this.cboSerialNo, this.OnSerialNoTextChanged);
            this.cboDurableId.SelectedIndexChanged += this.OnDurableIdPicked;
            this.cboLotId.SelectedIndexChanged += this.OnLotIdPicked;
            this.cboSerialNo.SelectedIndexChanged += this.OnSerialNoPicked;

            this.gridTransports.RowKeyMember = Schemas.Transport.RowKey;
            this.BindActionFilter(this.cboActionFilter, CandidateActions(), Schemas.Transport.RowKey, this.OnActionFilterChanged);
            this.gridWafers.RowKeyMember = Schemas.DurableWafer.RowKey;
            this.gridChips.RowKeyMember = Schemas.DurableChip.RowKey;
            this.gridLamellas.RowKeyMember = Schemas.DurableLamella.RowKey;
            this.gridHistory.RowKeyMember = Schemas.TransportHistory.RowKey;
            this.ApplyTypeLayout(Schemas.Transport.DurableTyp.Foup.Value);

            this.ConfigureActionDropDown(this.ddbManualIn);
            this.ConfigureActionDropDown(this.ddbManualOut);
            this.btnChangeDest.IconGlyph = MenuGlyphs.For(TransportManagementPresenter.ChangeDestLabel);
            this.PopulateMenu();

            this.fieldInfo.ClearValues();
            this.ClearDependents();
            this.RefreshActionStates();
            this.searchReady = true;
            this.LoadCandidates();
        }

        private static DataTable TypeTable()
        {
            DataTable table = new DataTable();
            table.Columns.Add(Schemas.Transport.DurableTyp.Name, typeof(string));

            foreach (string code in Schemas.Transport.DurableTyp.ValueCodes())
            {
                table.Rows.Add(code);
            }

            return table;
        }

        private string SelectedType()
        {
            DataRowView selected = this.cboType.SelectedItem as DataRowView;

            return selected == null ? string.Empty : Schemas.Transport.DurableTyp.Text(selected.Row);
        }

        private void OnTypeChanged(object sender, EventArgs e)
        {
            if (!this.searchReady || this.criteriaResetting)
            {
                return;
            }

            this.LoadCandidates();
        }

        private void WatchCandidateText(ModernComboBox combo, System.Windows.Controls.TextChangedEventHandler handler)
        {
            if (combo.Child != null)
            {
                combo.Child.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, handler, true);
            }
        }

        private void OnDurableIdTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!this.candidateBinding)
            {
                this.BeginInvoke(new MethodInvoker(this.ApplyDurableIdChange));
            }
        }

        private void OnLotIdTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!this.candidateBinding)
            {
                this.BeginInvoke(new MethodInvoker(this.ApplyLotIdChange));
            }
        }

        private void OnSerialNoTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!this.candidateBinding)
            {
                this.BeginInvoke(new MethodInvoker(this.ApplySerialNoChange));
            }
        }

        private void OnDurableIdPicked(object sender, EventArgs e)
        {
            this.MarkUserPick(0);
        }

        private void OnLotIdPicked(object sender, EventArgs e)
        {
            this.MarkUserPick(1);
        }

        private void OnSerialNoPicked(object sender, EventArgs e)
        {
            this.MarkUserPick(2);
        }

        private void MarkUserPick(int index)
        {
            if (this.candidateBinding || this.PickerCombo(index).SelectedIndex < 0 || !this.autoFilled[index])
            {
                return;
            }

            this.autoFilled[index] = false;
            this.BeginInvoke(new MethodInvoker(() => this.ApplyPickerChange(index)));
        }

        private void ApplyDurableIdChange()
        {
            this.ApplyPickerChange(0);
        }

        private void ApplyLotIdChange()
        {
            this.ApplyPickerChange(1);
        }

        private void ApplySerialNoChange()
        {
            this.ApplyPickerChange(2);
        }

        private ModernComboBox PickerCombo(int index)
        {
            switch (index)
            {
                case 0:
                    return this.cboDurableId;

                case 1:
                    return this.cboLotId;

                default:
                    return this.cboSerialNo;
            }
        }

        private string KnownPickerValue(int index)
        {
            return DurableManagementPresenter.CandidateValue(
                    this.candidateData, CandidateColumns[index], this.PickerCombo(index).Text.Trim());
        }

        private string[] KnownPickerValues()
        {
            return new string[] { this.KnownPickerValue(0), this.KnownPickerValue(1), this.KnownPickerValue(2) };
        }

        private string[] UserPickerValues()
        {
            string[] values = this.KnownPickerValues();

            for (int index = 0; index < values.Length; index++)
            {
                if (this.autoFilled[index])
                {
                    values[index] = string.Empty;
                }
            }

            return values;
        }

        private static string[] Without(string[] values, int index)
        {
            string[] copy = (string[])values.Clone();
            copy[index] = string.Empty;
            return copy;
        }

        private void ApplyPickerChange(int changed)
        {
            if (!this.searchReady)
            {
                return;
            }

            this.autoFilled[changed] = false;

            for (int index = 0; index < this.autoFilled.Length; index++)
            {
                if (this.autoFilled[index])
                {
                    this.SetCandidateText(this.PickerCombo(index), string.Empty);
                    this.autoFilled[index] = false;
                }
            }

            string[] values = this.KnownPickerValues();
            string picked = values[changed];

            if (this.PickerCombo(changed).Text.Trim().Length == 0)
            {
                for (int index = changed + 1; index < values.Length; index++)
                {
                    if (this.PickerCombo(index).Text.Trim().Length > 0)
                    {
                        this.SetCandidateText(this.PickerCombo(index), string.Empty);
                    }

                    values[index] = string.Empty;
                }
            }

            if (picked.Length > 0)
            {
                for (int index = 0; index < values.Length; index++)
                {
                    if (index == changed || values[index].Length == 0)
                    {
                        continue;
                    }

                    string[] pair = new string[values.Length];
                    pair[changed] = picked;
                    pair[index] = values[index];

                    if (!DurableManagementPresenter.CompatibleCandidates(this.candidateData, CandidateColumns, pair))
                    {
                        this.SetCandidateText(this.PickerCombo(index), string.Empty);
                        values[index] = string.Empty;
                    }
                }
            }

            string[] userValues = (string[])values.Clone();
            int fillLimit = this.PickerCombo(changed).Text.Trim().Length > 0 ? values.Length : changed;

            if (string.Join(string.Empty, values).Length > 0)
            {
                for (int index = 0; index < fillLimit; index++)
                {
                    if (index == changed || values[index].Length > 0)
                    {
                        continue;
                    }

                    string single = DurableManagementPresenter.SingleCandidate(
                            this.candidateData, CandidateColumns[index], CandidateColumns, Without(values, index));

                    if (single.Length > 0)
                    {
                        this.SetCandidateText(this.PickerCombo(index), single);
                        this.autoFilled[index] = true;
                        values[index] = single;
                    }
                }
            }

            this.BindPickerLists(userValues, this.PickerCombo(changed).Text.Trim().Length == 0 ? -1 : changed);
            this.Debounce(channelPickSearch, 300, new MethodInvoker(this.SearchPicks));
        }

        private void SearchPicks()
        {
            this.SearchIfPicksChanged(this.UserPickerValues());
        }

        private void BindPickerLists(string[] values, int skip)
        {
            for (int index = 0; index < values.Length; index++)
            {
                if (index == skip)
                {
                    continue;
                }

                this.BindCandidates(this.PickerCombo(index), DurableManagementPresenter.CandidateList(
                        this.candidateData, CandidateColumns[index], CandidateColumns, Without(values, index)));
            }
        }

        private void SearchIfPicksChanged(string[] values)
        {
            string key = string.Join("|", values);

            if (key == this.appliedPickerKey)
            {
                return;
            }

            this.appliedPickerKey = key;
            this.ApplyQuery(values);
            this.ExecuteSearch(true);
        }

        private void ApplyQuery(string[] values)
        {
            this.queryType = this.SelectedType();
            this.queryDurableId = values[0];
            this.queryLotId = values[1];
            this.querySerialNo = values[2];
        }

        private async void LoadCandidates()
        {
            string durableType = this.SelectedType();
            this.ClearCandidates();

            LoadOutcome<DataTable> outcome = await this.FetchAsync(
                    channelCandidates,
                    () => this.GetTransportCandidates(RequestParameters.Of(
                            Schemas.Transport.DurableTyp, durableType)),
                    true);

            if (!outcome.IsCurrent || outcome.Failure != null)
            {
                return;
            }

            this.candidateData = outcome.Value;
            this.BindPickerLists(new string[] { string.Empty, string.Empty, string.Empty }, -1);
        }

        private void ClearCandidates()
        {
            this.CancelDebounce(channelPickSearch);
            this.candidateData = null;
            Array.Clear(this.autoFilled, 0, this.autoFilled.Length);

            for (int index = 0; index < CandidateColumns.Length; index++)
            {
                this.SetCandidateText(this.PickerCombo(index), string.Empty);
                this.BindCandidates(this.PickerCombo(index), null);
            }

            this.appliedPickerKey = "||";
        }

        private void SetCandidateText(ModernComboBox combo, string text)
        {
            this.candidateBinding = true;

            try
            {
                combo.SelectedIndex = -1;
                combo.Text = text;
            }
            finally
            {
                this.candidateBinding = false;
            }
        }

        private void BindCandidates(ModernComboBox combo, DataTable items)
        {
            string typed = combo.Text;
            this.candidateBinding = true;

            try
            {
                combo.DataSource = items;
                combo.SelectedIndex = -1;
                combo.Text = typed;
            }
            finally
            {
                this.candidateBinding = false;
            }
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            if (!this.searchReady)
            {
                return;
            }

            this.CancelDebounce(channelPickSearch);
            string[] values = this.UserPickerValues();
            this.ClearGridSorts();
            this.appliedPickerKey = string.Join("|", values);
            this.ApplyQuery(values);
            this.ExecuteSearch(false);
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            this.ClearGridSorts();
            this.InvalidateChannel(channelList);
            this.ResetBusy();
            this.criteriaResetting = true;

            try
            {
                this.cboType.SelectedIndex = -1;
            }
            finally
            {
                this.criteriaResetting = false;
            }

            this.ApplyQuery(new string[] { string.Empty, string.Empty, string.Empty });
            this.transportData = null;
            this.listReady = false;
            this.ResetActionFilter(this.cboActionFilter);
            this.CountActionFilter(this.cboActionFilter, null);
            this.ShowTransports(string.Empty, string.Empty);
            this.ApplySelection(false);
            this.LoadCandidates();
        }

        private async void ExecuteSearch(bool silent)
        {
            string type = this.queryType;
            string durableId = this.queryDurableId;
            string lotId = this.queryLotId;
            string reqSerialNo = this.querySerialNo;
            this.listReady = false;

            IDisposable busy = silent ? null : this.Busy("Loading transports...", durableId.Length == 0 ? type : durableId);
            LoadOutcome<DataTable> outcome;

            try
            {
                outcome = await this.FetchAsync(
                        channelList,
                        () => this.GetTransports(RequestParameters.Of(
                                Schemas.Transport.DurableTyp, type,
                                Schemas.Transport.DurableId, durableId,
                                Schemas.Transport.LotId, lotId,
                                Schemas.Lot.ReqSerialNo, reqSerialNo)),
                        silent);
            }
            finally
            {
                if (busy != null)
                {
                    busy.Dispose();
                }
            }

            if (!outcome.IsCurrent)
            {
                return;
            }

            if (outcome.Failure != null || outcome.Value == null)
            {
                this.RefreshActionStates();
                return;
            }

            this.BindTransports(outcome.Value, silent ? string.Empty : durableId, silent);
        }

        private void BindTransports(DataTable incoming, string typedId, bool silent)
        {
            string keepId = this.SelectedDurableId();
            DataTable transports = incoming.Copy();

            this.transportData = transports;
            this.listReady = true;
            TransportFields(transports).Apply(this.fieldInfo);
            this.CountActionFilter(this.cboActionFilter, transports);
            this.ShowTransports(typedId, keepId);
            this.ApplySelection(silent);
        }

        private void ShowTransports(string firstId, string secondId)
        {
            DataTable shown = this.FilterActionRows(this.cboActionFilter, this.transportData);

            this.listBinding = true;

            try
            {
                this.boundTransports = shown;
                this.gridTransports.FilterValueSource = object.ReferenceEquals(shown, this.transportData) ? null : this.transportData;
                this.gridTransports.DataSource = shown;
                this.gridTransports.SelectedIndex = -1;

                if (!this.SelectTransport(firstId) && !this.SelectTransport(secondId)
                        && shown != null && shown.DefaultView.Count > 0)
                {
                    this.gridTransports.SelectedIndex = 0;
                }
            }
            finally
            {
                this.listBinding = false;
            }
        }

        private void OnActionFilterChanged()
        {
            if (this.transportData == null)
            {
                return;
            }

            string previousId = this.SelectedDurableId();
            this.ShowTransports(previousId, string.Empty);

            if (this.SelectedDurableId() != previousId)
            {
                this.ApplySelection(false);
            }
        }

        private static List<ActionRuleGroup> CandidateActions()
        {
            List<ActionRuleGroup> actions = new List<ActionRuleGroup>();

            foreach (DurableAction action in TransportManagementPresenter.Actions)
            {
                actions.Add(new ActionRuleGroup(action.Key, action.Label, RulesFor(action.Key), false));
            }

            return actions;
        }

        private bool SelectTransport(string durableId)
        {
            if (this.boundTransports == null || durableId.Length == 0)
            {
                return false;
            }

            foreach (DataRowView row in this.boundTransports.DefaultView)
            {
                if (string.Equals(TransportManagementPresenter.Id(row.Row), durableId, StringComparison.OrdinalIgnoreCase))
                {
                    this.gridTransports.SelectedItem = row;
                    return true;
                }
            }

            return false;
        }

        private void OnListSelectionChanged(object sender, EventArgs e)
        {
            if (!this.searchReady || this.listBinding)
            {
                return;
            }

            this.ApplySelection(false);
        }

        private void ApplySelection(bool silent)
        {
            DataRow transport = this.SelectedTransport();

            if (transport == null)
            {
                this.fieldInfo.ClearValues();
                this.ClearDependents();
                this.RefreshActionStates();
                return;
            }

            string durableId = TransportManagementPresenter.Id(transport);
            this.fieldInfo.SetRow(transport);
            this.ApplyTypeLayout(Schemas.Transport.DurableTyp.Text(transport));
            this.InvalidateDependents();

            if (silent && !string.Equals(durableId, this.shownDurableId, StringComparison.Ordinal))
            {
                this.EmptyDependents();
            }

            this.shownDurableId = durableId;
            this.RefreshActionStates();
            this.pageHistory.Text = historyTitle + " — " + durableId;
            this.LoadDependents(transport, silent);
        }

        private static bool IsTray(string durableType)
        {
            return durableType == Schemas.Transport.DurableTyp.Tray.Value;
        }

        private void ApplyTypeLayout(string durableType)
        {
            string layout = IsTray(durableType)
                    ? Schemas.Transport.DurableTyp.Tray.Value
                    : Schemas.Transport.DurableTyp.Foup.Value;

            if (this.layoutType == layout)
            {
                return;
            }

            this.layoutType = layout;
            this.tabContent.SuspendLayout();

            try
            {
                this.tabContent.Controls.Remove(this.pageWaferList);
                this.tabContent.Controls.Remove(this.pageChipList);
                this.tabContent.Controls.Remove(this.pageLamellaList);

                if (IsTray(layout))
                {
                    this.tabContent.Controls.Add(this.pageChipList);
                    this.tabContent.Controls.Add(this.pageLamellaList);
                }
                else
                {
                    this.tabContent.Controls.Add(this.pageWaferList);
                }
            }
            finally
            {
                this.tabContent.ResumeLayout(true);
            }

            this.tabContent.SelectedIndex = 0;
            this.ClearContents();
        }

        private void InvalidateDependents()
        {
            this.InvalidateChannel(channelWafers);
            this.InvalidateChannel(channelChips);
            this.InvalidateChannel(channelLamellas);
            this.InvalidateChannel(channelHistory);
        }

        private void ClearDependents()
        {
            this.contentCover.Reset();
            this.historyCover.Reset();
            this.InvalidateDependents();
            this.ClearContents();
            this.ClearHistory();
            this.shownDurableId = string.Empty;
            this.pageHistory.Text = historyTitle;
        }

        private void EmptyDependents()
        {
            this.BindWafers(EmptyCopy(this.gridWafers.DataSource));
            this.BindChips(EmptyCopy(this.gridChips.DataSource));
            this.BindLamellas(EmptyCopy(this.gridLamellas.DataSource));

            DataTable history = EmptyCopy(this.gridHistory.DataSource);

            if (history == null)
            {
                this.ClearHistory();
                return;
            }

            this.gridHistory.DataSource = history;
            this.gridHistory.StatusText = string.Empty;
        }

        private static DataTable EmptyCopy(object source)
        {
            DataTable table = source as DataTable;
            DataView view = source as DataView;

            if (table == null && view != null)
            {
                table = view.Table;
            }

            return table == null ? null : table.Clone();
        }

        private void ClearContents()
        {
            this.BindWafers(null);
            this.BindChips(null);
            this.BindLamellas(null);
        }

        private void ClearHistory()
        {
            this.gridHistory.DataSource = null;
            this.gridHistory.StatusText = string.Empty;
        }

        private void LoadDependents(DataRow transport, bool silent)
        {
            string durableId = TransportManagementPresenter.Id(transport);

            if (IsTray(this.layoutType))
            {
                this.LoadDependent(channelChips, () => this.GetTransportChips(transport), this.BindChips, silent, this.contentCover);
                this.LoadDependent(channelLamellas, () => this.GetTransportLamellas(transport), this.BindLamellas, silent, this.contentCover);
            }
            else
            {
                this.LoadDependent(channelWafers, () => this.GetTransportWafers(transport), this.BindWafers, silent, this.contentCover);
            }

            this.LoadDependent(channelHistory, () => this.GetTransportHistory(transport),
                    table => this.BindHistory(table, durableId), silent, this.historyCover);
        }

        private async void LoadDependent(
                string channel, Func<DataTable> request, Action<DataTable> bind, bool silent, DependentCover cover)
        {
            if (!silent)
            {
                cover.Begin();
            }

            LoadOutcome<DataTable> outcome;

            try
            {
                outcome = await this.FetchAsync(channel, request, silent);
            }
            finally
            {
                if (!silent)
                {
                    cover.End();
                }
            }

            if (!outcome.IsCurrent)
            {
                return;
            }

            bind(outcome.Failure != null ? null : outcome.Value);
        }

        private void BindWafers(DataTable wafers)
        {
            this.BindContent(this.gridWafers, this.pageWaferList, WaferColumns(wafers), wafers);
        }

        private void BindChips(DataTable chips)
        {
            this.BindContent(this.gridChips, this.pageChipList, ChipColumns(chips), chips);
        }

        private void BindLamellas(DataTable lamellas)
        {
            this.BindContent(this.gridLamellas, this.pageLamellaList, LamellaColumns(lamellas), lamellas);
        }

        private void BindContent(ModernDataGrid grid, ModernTabPage page, GridColumns columns, DataTable table)
        {
            columns.Bind(grid);

            page.BadgeCount = table == null ? 0 : table.Rows.Count;
        }

        private void BindHistory(DataTable history, string durableId)
        {
            if (history == null)
            {
                this.ClearHistory();
                return;
            }

            LotHistoryPresenter.AddDurationColumn(history);
            this.gridHistory.DataSource = history;
            this.gridHistory.StatusText = durableId + LotHistoryPresenter.CycleTimeSuffix(history);
        }

        private DataRow SelectedTransport()
        {
            DataRowView selected = this.gridTransports.SelectedItem as DataRowView;

            return selected == null || TransportManagementPresenter.Id(selected.Row).Length == 0 ? null : selected.Row;
        }

        private string SelectedDurableId()
        {
            return TransportManagementPresenter.Id(this.SelectedTransport());
        }

        private DataRow TransportRow(string durableId)
        {
            if (this.transportData == null || string.IsNullOrEmpty(durableId))
            {
                return null;
            }

            foreach (DataRow row in this.transportData.Rows)
            {
                if (string.Equals(TransportManagementPresenter.Id(row), durableId, StringComparison.Ordinal))
                {
                    return row;
                }
            }

            return null;
        }

        private void ConfigureActionDropDown(ModernDropDownButton dropDown)
        {
            dropDown.DisplayMember = TransportManagementPresenter.MenuLabelColumn;
            dropDown.ValueMember = TransportManagementPresenter.MenuValueColumn;
            dropDown.EnabledMember = TransportManagementPresenter.MenuEnabledColumn;
            dropDown.GlyphMember = TransportManagementPresenter.MenuGlyphColumn;
            dropDown.AccentTextMember = TransportManagementPresenter.MenuAccentColumn;
            dropDown.IconGlyph = MenuGlyphs.For(dropDown.Text);
        }

        private void RefreshActionStates()
        {
            DataRow row = this.SelectedTransport();

            this.RefreshActionDropDown(this.ddbManualIn, TransportManagementPresenter.ManualInActions, row);
            this.RefreshActionDropDown(this.ddbManualOut, TransportManagementPresenter.ManualOutActions, row);
            this.ApplyActionReason(this.btnChangeDest, this.ActionReason(TransportManagementPresenter.ActionChangeDest, row));

            this.lblTarget.Text = TransportManagementPresenter.StatusLineText(row);
        }

        private void RefreshActionDropDown(ModernDropDownButton dropDown, IList<DurableAction> actions, DataRow row)
        {
            dropDown.DataSource = TransportManagementPresenter.BuildGatedMenuTable(actions, key => this.ActionEnabled(key, row));
            dropDown.Enabled = this.listReady && row != null;
        }

        private string ActionReason(string key, DataRow transport)
        {
            return TransportActionReason(key, transport, this.listReady);
        }

        private bool ActionEnabled(string key, DataRow transport)
        {
            return this.ActionReason(key, transport) == null;
        }

        private void OnActionClicked(object sender, DropDownItemClickedEventArgs e)
        {
            this.ExecuteAction(e.Value as string);
        }

        private void OnChangeDestClick(object sender, EventArgs e)
        {
            this.ExecuteAction(TransportManagementPresenter.ActionChangeDest);
        }

        private void ExecuteAction(string key)
        {
            DataRow row = this.SelectedTransport();

            if (!TransportManagementPresenter.IsActionKey(key) || !this.ActionEnabled(key, row))
            {
                return;
            }

            switch (key)
            {
                case TransportManagementPresenter.ActionManualIn:
                    this.ShowManualInDialog(row);
                    break;

                case TransportManagementPresenter.ActionManualOut:
                    this.ShowManualOutDialog(row);
                    break;

                case TransportManagementPresenter.ActionManualInCancel:
                case TransportManagementPresenter.ActionManualOutCancel:
                    this.ShowManualCancelDialog(row, key);
                    break;

                case TransportManagementPresenter.ActionChangeDest:
                    this.ShowChangeDestDialog(row);
                    break;
            }
        }

        protected virtual void ShowManualInDialog(DataRow transport)
        {
            TransportManualInDialogOptions options = new TransportManualInDialogOptions();
            options.Title = TransportManagementPresenter.ManualInLabel + " — " + TransportManagementPresenter.Id(transport);
            options.OkText = TransportManagementPresenter.ManualInLabel;
            options.DefaultDescription = DefaultDescriptions.ManualInDurable;
            options.Source = ActionRows.Copy(transport);

            using (TransportManualInDialogForm dialog = new TransportManualInDialogForm(options))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                this.ProcessManualIn(options.Source, RequestParameters.Of(
                        Schemas.EquipmentExt.EqpId, dialog.EqpId,
                        Schemas.PortDet.PortNm, dialog.PortNm,
                        Schemas.Criteria.Description, dialog.Description));
            }
        }

        protected virtual void ShowManualOutDialog(DataRow transport)
        {
            TransportManualOutDialogOptions options = new TransportManualOutDialogOptions();
            options.Title = TransportManagementPresenter.ManualOutLabel + " — " + TransportManagementPresenter.Id(transport)
                    + " · " + Schemas.Durable.EqpId.Text(transport);
            options.OkText = TransportManagementPresenter.ManualOutLabel;
            options.DefaultDescription = DefaultDescriptions.ManualOutDurable;
            options.Source = ActionRows.Copy(transport);

            using (TransportManualOutDialogForm dialog = new TransportManualOutDialogForm(options))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                this.ProcessManualOut(options.Source, RequestParameters.Of(
                        Schemas.PortDet.PortNm, dialog.PortNm,
                        Schemas.Criteria.Description, dialog.Description));
            }
        }

        protected virtual void ShowManualCancelDialog(DataRow transport, string actionKey)
        {
            bool inCancel = actionKey == TransportManagementPresenter.ActionManualInCancel;
            string label = inCancel ? TransportManagementPresenter.ManualInCancelLabel : TransportManagementPresenter.ManualOutCancelLabel;
            TransportManualCancelDialogOptions options = new TransportManualCancelDialogOptions();
            options.Title = label + " — " + TransportManagementPresenter.Id(transport);
            options.OkText = label;
            options.DefaultDescription = inCancel ? DefaultDescriptions.ManualInCancel : DefaultDescriptions.ManualOutCancel;
            options.Source = ActionRows.Copy(transport);

            using (TransportManualCancelDialogForm dialog = new TransportManualCancelDialogForm(options))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                this.ProcessManualCancel(options.Source, actionKey, RequestParameters.Of(Schemas.Criteria.Description, dialog.Description));
            }
        }

        protected virtual void ShowChangeDestDialog(DataRow transport)
        {
            TransportChangeDestDialogOptions options = new TransportChangeDestDialogOptions();
            options.Title = TransportManagementPresenter.ChangeDestLabel + " — " + TransportManagementPresenter.Id(transport);
            options.OkText = TransportManagementPresenter.ChangeDestLabel;
            options.DefaultDescription = DefaultDescriptions.ChangeDestination;
            options.Source = ActionRows.Copy(transport);

            using (TransportChangeDestDialogForm dialog = new TransportChangeDestDialogForm(options))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                this.ProcessChangeDest(options.Source, RequestParameters.Of(
                        Schemas.EquipmentExt.EqpId, dialog.EqpId,
                        Schemas.PortDet.PortNm, dialog.PortNm,
                        Schemas.Criteria.Description, dialog.Description));
            }
        }

        private bool StillAllows(string key, DataRow transport)
        {
            string reason = this.ActionReason(key, this.TransportRow(TransportManagementPresenter.Id(transport)));

            if (reason != null)
            {
                this.ShowWarningMessage(reason);
                return false;
            }

            return true;
        }

        private void ProcessManualIn(DataRow transport, RequestParameters parameters)
        {
            if (!this.StillAllows(TransportManagementPresenter.ActionManualIn, transport))
            {
                return;
            }

            string eqpId = parameters.Value(Schemas.EquipmentExt.EqpId);
            string portNm = parameters.Value(Schemas.PortDet.PortNm);

            if (ResponseColumns.IsBlank(eqpId) || ResponseColumns.IsBlank(portNm))
            {
                return;
            }

            this.Process(
                    () => this.ManualInTransport(transport, parameters),
                    TransportManagementPresenter.ManualInLabel + " " + TransportManagementPresenter.Id(transport)
                            + " → " + eqpId + " " + portNm + "…");
        }

        private void ProcessManualOut(DataRow transport, RequestParameters parameters)
        {
            if (!this.StillAllows(TransportManagementPresenter.ActionManualOut, transport))
            {
                return;
            }

            string eqpId = Schemas.Durable.EqpId.Text(transport);
            string portNm = parameters.Value(Schemas.PortDet.PortNm);

            if (ResponseColumns.IsBlank(eqpId) || ResponseColumns.IsBlank(portNm))
            {
                return;
            }

            this.Process(
                    () => this.ManualOutTransport(transport, parameters),
                    TransportManagementPresenter.ManualOutLabel + " " + TransportManagementPresenter.Id(transport)
                            + " → " + eqpId + " " + portNm + "…");
        }

        private void ProcessManualCancel(DataRow transport, string actionKey, RequestParameters parameters)
        {
            if (!this.StillAllows(actionKey, transport))
            {
                return;
            }

            if (actionKey == TransportManagementPresenter.ActionManualInCancel)
            {
                this.Process(
                        () => this.ManualInCancelTransport(transport, parameters),
                        TransportManagementPresenter.ManualInCancelLabel + " " + TransportManagementPresenter.Id(transport) + "…");
                return;
            }

            this.Process(
                    () => this.ManualOutCancelTransport(transport, parameters),
                    TransportManagementPresenter.ManualOutCancelLabel + " " + TransportManagementPresenter.Id(transport) + "…");
        }

        private void ProcessChangeDest(DataRow transport, RequestParameters parameters)
        {
            if (!this.StillAllows(TransportManagementPresenter.ActionChangeDest, transport))
            {
                return;
            }

            string durableId = TransportManagementPresenter.Id(transport);
            string eqpId = parameters.Value(Schemas.EquipmentExt.EqpId);

            if (ResponseColumns.IsBlank(durableId) || ResponseColumns.IsBlank(eqpId))
            {
                return;
            }

            string destination = (eqpId + " " + parameters.Value(Schemas.PortDet.PortNm)).Trim();

            this.Process(
                    () => this.ChangeDestTransport(transport, parameters),
                    TransportManagementPresenter.ChangeDestLabel + " " + durableId + " → " + destination + "…");
        }

        private void Process(Func<DataActionResult> call, string busyText)
        {
            if (!this.listReady)
            {
                return;
            }

            this.RunAction(
                    call,
                    delegate(DataActionResult reply)
                    {
                        this.ShowToast(
                                reply.Message.Length > 0 ? reply.Message : "Done.",
                                ToastKind.Success);
                        this.ExecuteSearch(true);
                    },
                    busyText);
        }

        private void PopulateMenu()
        {
            this.menuTransport.Items.Clear();
            this.AppendMenuGroup(this.ddbManualIn.Text, TransportManagementPresenter.ManualInActions);
            this.AppendMenuGroup(this.ddbManualOut.Text, TransportManagementPresenter.ManualOutActions);
            this.menuTransport.Items.Add(
                    this.CreateMenuItem(TransportManagementPresenter.Of(TransportManagementPresenter.ActionChangeDest)));
        }

        private void AppendMenuGroup(string groupText, IList<DurableAction> actions)
        {
            ToolStripMenuItem group = MenuGlyphs.CreateItem(groupText);
            group.DropDown.Renderer = this.menuTransport.Renderer;

            foreach (DurableAction action in actions)
            {
                group.DropDownItems.Add(this.CreateMenuItem(action));
            }

            this.menuTransport.Items.Add(group);
        }

        private ToolStripMenuItem CreateMenuItem(DurableAction action)
        {
            ToolStripMenuItem item = MenuGlyphs.CreateItem(action.Label);
            item.Tag = action.Key;
            item.Click += this.OnMenuActionClick;
            return item;
        }

        private void OnMenuTransportOpening(object sender, CancelEventArgs e)
        {
            DataRow row = this.SelectedTransport();

            foreach (object entry in this.menuTransport.Items)
            {
                ToolStripMenuItem top = entry as ToolStripMenuItem;

                if (top == null)
                {
                    continue;
                }

                this.ApplyMenuReason(top, row);

                foreach (object child in top.DropDownItems)
                {
                    this.ApplyMenuReason(child as ToolStripMenuItem, row);
                }
            }
        }

        private void ApplyMenuReason(ToolStripMenuItem item, DataRow row)
        {
            string key = item == null ? null : item.Tag as string;

            if (key != null && TransportManagementPresenter.IsActionKey(key))
            {
                ApplyActionReason(item, this.ActionReason(key, row));
            }
        }

        private void OnMenuActionClick(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            if (item != null)
            {
                this.ExecuteAction(item.Tag as string);
            }
        }
    }
}
