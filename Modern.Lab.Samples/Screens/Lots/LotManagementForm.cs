using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Text;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Data;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Contracts;
using Modern.Lab.Samples.Contracts;
using Modern.Lab.WinForms.Controls.Selection;
using Modern.Lab.Hosting.Messaging;
using Modern.Lab.Hosting.ResponseContracts;
using Modern.Lab.Samples.Services;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Display;
using Modern.Lab.WinForms.Controls.Input;
using Modern.Lab.Hosting.NewItems;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Samples
{

    public partial class LotManagementForm : ModernFormBase
    {
        private DataTable lotData;
        private DataTable boundLots;
        private bool waferBinding;
        private readonly NewItemTracker newItems = new NewItemTracker();
        private readonly NewItemTracker lotHistoryNewItems = new NewItemTracker();
        private readonly NewItemTracker waferHistoryNewItems = new NewItemTracker();
        private string newItemCriteria;
        private DataTable waferData;
        private DataTable lotHistoryData;
        private DataTable waferHistoryData;
        private DataTable candidateData;
        private string candidateKey;
        private string loadedCandidateKey;
        private string appliedPickerKey = "|";
        private bool candidateBinding;

        private const string channelTypes = "subProdTyps";
        private const string channelLots = "lots";
        private const string channelCandidates = "candidates";
        private const string channelCandidateQueue = "candidateQueue";
        private const string channelLinkedLot = "linkedLot";
        private const string allCandidatesKey = "||";
        private const string channelLotIdFilter = "lotIdFilter";
        private const string channelSerialNoFilter = "serialNoFilter";
        private const string channelWafers = "wafers";
        private const string channelLotHistory = "lotHistory";
        private const string channelWaferHistory = "waferHistory";
        private const string channelTrays = "trays";

        private const int waferSelectionDelay = 300;
        private const string lotHistoryTitle = "Lot History";

        private bool gridBinding;
        private int lotSelectionVersion;

        private bool searchReady;
        private bool typesFailed;
        private bool firstListSkipped;
        private bool linkApplying;
        private int linkVersion;
        private IDisposable linkBusy;
        private int listSearchVersion;
        private bool linkedListPending;
        private bool linkedListDropped;
        private IDisposable linkedListBusy;
        private bool linkProbeFailed;
        private Exception linkFailure;
        private string missingLot = string.Empty;
        private string pendingLot = string.Empty;
        private readonly LinkedLotNotice lotNotice;
        private string waferSubProdTyp = string.Empty;

        private readonly DependentCover waferCover;
        private readonly DependentCover historyCover;

        public LotManagementForm()
        {
            this.InitializeComponent();
            this.lotNotice = new LinkedLotNotice(this, this.ShowWarningMessage);
            SearchBandLayout.Attach(this.searchCard,
                    new SearchBandLayout.Field[]
                    {
                        SearchBandLayout.Pair(this.lblType, this.cboType),
                        SearchBandLayout.Pair(this.chkCreateDate, this.lblCreate, this.dtpCreate),
                        SearchBandLayout.Pair(this.lblLotId, this.cboLotId),
                        SearchBandLayout.Pair(this.lblSerialNo, this.cboSerialNo),
                    },
                    new Control[] { this.btnReset, this.btnRefresh },
                    HorizontalAlignment.Right);

            this.waferCover = new DependentCover(this.waferBusy);
            this.historyCover = new DependentCover(this.historyBusy);

            this.InitializeModernForm(this.midPanel);
            this.RegisterRefreshShortcut(this.btnRefresh);

            this.DeferredResize = true;

            this.RegisterFindShortcut(this.gridLots, this.gridLotHistory, this.gridWaferHistory);

            this.menuLot.Renderer = new Modern.Lab.WinForms.Rendering.ModernMenuRenderer();
        }

        protected override void ShowRequestInfoDialog(DataTable requestInfo)
        {
            using (RequestInfoDialogForm dialog = new RequestInfoDialogForm())
            {
                dialog.SetRequest(requestInfo, RequestSampleFirstColumn, RequestPurposeColumn);
                dialog.ShowDialog(this);
            }
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            this.cboType.UseEntity(Schemas.CommonTypeDet);
            this.cboType.DropDownStyle = ComboBoxStyle.DropDown;
            this.cboType.AutoCompleteMode = AutoCompleteMode.Suggest;
            this.cboType.AutoCompleteSource = AutoCompleteSource.ListItems;

            DateTime today = DateTime.Today;
            this.dtpCreate.SetRange(today.AddMonths(-1), today);
            this.dtpCreate.RangeChanged += this.OnCreateRangeChanged;

            this.cboLotId.DisplayMember = Schemas.Lot.LotId.Name;
            this.cboLotId.ValueMember = Schemas.Lot.LotId.Name;
            this.cboSerialNo.DisplayMember = Schemas.Lot.ReqSerialNo.Name;
            this.cboSerialNo.ValueMember = Schemas.Lot.ReqSerialNo.Name;
            this.WatchCandidateText(this.cboLotId, this.OnLotIdTextChanged);
            this.WatchCandidateText(this.cboSerialNo, this.OnSerialNoTextChanged);

            this.gridLots.RowKeyMember = Schemas.Lot.RowKey;
            this.gridLots.CellLinkClick += this.OnReqSerialNoLinkClick;
            this.BindActionFilter(this.cboActionFilter, CandidateActions(), Schemas.Lot.RowKey, this.OnActionFilterChanged);
            this.fieldInfo.FieldLinkClick += this.OnInfoLinkClick;
            this.gridWaferHistory.CellLinkClick += this.OnReqSerialNoLinkClick;

            this.gridWafers.RowKeyMember = Schemas.Wafer.RowKey;
            this.ApplyWaferSubProdTyp(Schemas.Lot.SubProdTyp.Wafer.Value);

            this.fieldInfo.Columns = 7;

            this.gridLotHistory.RowKeyMember = Schemas.LotHistory.RowKey;
            this.gridWaferHistory.RowKeyMember = Schemas.WaferHistory.RowKey;
            this.gridWaferHistory.RowForegroundMember = JudgeHistoryColors.ColorColumn;

            this.PopulateMenu();

            this.ConfigureActionDropDown(this.ddbCreate);
            this.ConfigureActionDropDown(this.ddbHold);
            this.ConfigureActionDropDown(this.ddbChangeSpec);
            this.ConfigureActionDropDown(this.ddbScrap);

            this.RefreshActionStates();

            this.LoadTypes();
        }

        private async void LoadTypes()
        {
            this.typesFailed = false;
            LoadOutcome<DataTable> outcome = await this.FetchAsync(
                    channelTypes, () => this.GetLotTypes());

            if (!outcome.IsCurrent)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.typesFailed = true;
                this.pendingLot = string.Empty;
                return;
            }

            this.cboType.DataSource = outcome.Value;
            this.cboType.SelectedIndex = -1;

            this.searchReady = true;

            if (this.pendingLot.Length > 0)
            {
                string lotId = this.pendingLot;
                this.pendingLot = string.Empty;
                this.firstListSkipped = true;
                this.FindLinkedLot(lotId);
                return;
            }

            this.LoadFirstList();
        }

        private void LoadFirstList()
        {
            this.firstListSkipped = false;
            this.LoadCandidates();
            this.ExecuteSearch();
        }

        public void OpenLot(string lotId)
        {
            string lot = (lotId ?? string.Empty).Trim();

            if (lot.Length == 0)
            {
                return;
            }

            this.CancelLink();
            this.DropLinkedList();

            if (this.searchReady)
            {
                this.FindLinkedLot(lot);
                return;
            }

            this.pendingLot = lot;

            if (this.typesFailed)
            {
                this.LoadTypes();
            }
        }

        private void CancelLink()
        {
            this.linkVersion++;
            this.pendingLot = string.Empty;
            this.missingLot = string.Empty;
            this.linkFailure = null;
            this.lotNotice.Clear();
            this.ReleaseLinkProbe();
        }

        private void ReleaseLinkProbe()
        {
            IDisposable busy = this.linkBusy;

            if (busy == null && !this.linkProbeFailed)
            {
                return;
            }

            this.linkBusy = null;
            this.linkProbeFailed = false;
            this.InvalidateChannel(channelLinkedLot);

            if (busy != null)
            {
                busy.Dispose();
            }
        }

        private void DropLinkedList()
        {
            if (!this.linkedListPending)
            {
                return;
            }

            this.linkedListPending = false;
            this.linkedListDropped = true;
            this.appliedPickerKey = null;
            this.InvalidateChannel(channelLots);

            IDisposable busy = this.linkedListBusy;
            this.linkedListBusy = null;

            if (busy != null)
            {
                busy.Dispose();
            }
        }

        private void RestoreDroppedList()
        {
            if (this.linkedListDropped)
            {
                this.ExecuteSearch();
            }
        }

        private void NoteMissingLot(string lotId)
        {
            if (!this.linkedListDropped)
            {
                this.lotNotice.Note(lotId);
                return;
            }

            this.missingLot = lotId;
            this.ExecuteSearch();
        }

        private void AnnounceMissingLot()
        {
            if (this.missingLot.Length == 0)
            {
                return;
            }

            string lotId = this.missingLot;
            this.missingLot = string.Empty;
            this.lotNotice.Note(lotId);
        }

        private void AnnounceLinkFailure(bool withListFailure)
        {
            if (this.linkFailure == null)
            {
                return;
            }

            Exception failure = this.linkFailure;
            this.linkFailure = null;

            if (withListFailure)
            {
                failure.Data["Channel"] = channelLinkedLot;
                this.ShowServerFailure(failure);
                return;
            }

            this.ShowMissingLinkColumns(failure);
        }

        private void ShowMissingLinkColumns(Exception failure)
        {
            this.ShowErrorMessage(
                    this.QueryFailedCaption,
                    ResponseColumns.MissingWhy,
                    ResponseColumns.MissingNext,
                    failure.Message);
        }

        private DataTable FetchAllLotCandidates()
        {
            DataTable pairs = this.GetLotCandidates(RequestParameters.Of(
                    Schemas.Lot.SubProdTyp, string.Empty,
                    Schemas.Criteria.CrtFromDt, string.Empty,
                    Schemas.Criteria.CrtToDt, string.Empty));

            if (pairs != null && pairs.Rows.Count > 0 && !pairs.Columns.Contains(Schemas.Lot.LotId.Name))
            {
                throw new ResponseContractException(
                        "Lot candidates — missing column " + ResponseColumns.Missing(pairs, Schemas.Lot.LotId.Name));
            }

            return pairs;
        }

        protected override void OnLoadFailed(string channel, Exception failure)
        {
            if (channel == channelLinkedLot && failure is ResponseContractException)
            {
                return;
            }

            base.OnLoadFailed(channel, failure);
        }

        private async void FindLinkedLot(string lotId)
        {
            int version = ++this.linkVersion;
            string found = this.loadedCandidateKey == allCandidatesKey
                    ? LotManagementPresenter.CandidateValue(this.candidateData, Schemas.Lot.LotId.Name, lotId)
                    : string.Empty;

            if (found.Length > 0)
            {
                this.ApplyLinkedLot(found, this.candidateData);
                return;
            }

            this.ReleaseLinkProbe();
            IDisposable busy = this.Busy("Finding lot...", lotId);
            this.linkBusy = busy;
            LoadOutcome<DataTable> outcome;

            try
            {
                outcome = await this.FetchAsync(channelLinkedLot, () => this.FetchAllLotCandidates());
            }
            finally
            {
                if (this.linkBusy == busy)
                {
                    this.linkBusy = null;
                }

                busy.Dispose();
            }

            if (!outcome.IsCurrent || version != this.linkVersion)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.linkProbeFailed = true;
                bool missingColumns = outcome.Failure is ResponseContractException;

                if (this.linkedListDropped)
                {
                    if (missingColumns)
                    {
                        this.linkFailure = outcome.Failure;
                    }

                    this.ExecuteSearch();
                    return;
                }

                if (missingColumns)
                {
                    this.ShowMissingLinkColumns(outcome.Failure);
                }

                return;
            }

            DataTable pairs = outcome.Value;
            found = LotManagementPresenter.CandidateValue(pairs, Schemas.Lot.LotId.Name, lotId);

            if (found.Length == 0)
            {
                if (this.firstListSkipped)
                {
                    this.LoadFirstList();
                    this.lotNotice.Note(lotId);
                    return;
                }

                this.NoteMissingLot(lotId);
                return;
            }

            this.ApplyLinkedLot(found, pairs);
        }

        private void ApplyLinkedLot(string lotId, DataTable pairs)
        {
            this.firstListSkipped = false;
            this.InvalidateChannel(channelCandidates);
            this.linkApplying = true;

            try
            {
                this.cboType.SelectedIndex = -1;
                this.cboType.Text = string.Empty;
                this.chkCreateDate.Checked = false;
            }
            finally
            {
                this.linkApplying = false;
            }

            this.CancelDebounce(channelCandidateQueue);
            this.candidateKey = allCandidatesKey;
            this.loadedCandidateKey = allCandidatesKey;
            this.candidateData = pairs;
            this.ClearCandidateText();
            this.BindLotIdCandidates();
            this.SetCandidateText(this.cboLotId, lotId);
            this.BindSerialNoCandidates();

            string sentLotId = this.SelectedLotIdValue();
            this.appliedPickerKey = sentLotId + "|" + this.SelectedSerialNoValue();

            if (sentLotId.Length == 0)
            {
                this.NoteMissingLot(lotId);
                return;
            }

            this.ExecuteSearch(false, null, sentLotId);
        }

        private void BindLinkedLot(DataTable lots, string lotId, bool silent)
        {
            string rowId = LotManagementPresenter.CandidateValue(lots, Schemas.Lot.LotId.Name, lotId);

            this.linkApplying = true;
            this.gridBinding = true;

            try
            {
                this.ClearGridSorts();
                this.gridLots.ClearColumnFilters();
                this.ResetActionFilter(this.cboActionFilter);
            }
            finally
            {
                this.gridBinding = false;
                this.linkApplying = false;
            }

            this.BindLots(lots, rowId, silent, null, false, rowId.Length == 0);

            if (rowId.Length == 0)
            {
                this.lotNotice.Note(lotId);
            }
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            this.CancelLink();

            if (!this.searchReady)
            {
                this.LoadTypes();
                return;
            }

            this.ClearGridSorts();

            if (this.firstListSkipped)
            {
                this.LoadFirstList();
                return;
            }

            this.ExecuteSearch();
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            this.CancelLink();

            if (!this.searchReady)
            {
                this.LoadTypes();
                return;
            }

            this.firstListSkipped = false;
            this.linkedListDropped = false;
            this.ClearGridSorts();
            this.ResetActionFilter(this.cboActionFilter);
            this.cboType.SelectedIndex = -1;
            this.ClearCandidateText();
            this.chkCreateDate.Checked = true;

            DateTime today = DateTime.Today;
            this.dtpCreate.SetRange(today.AddMonths(-1), today);
            this.LoadCandidates();
            this.ExecuteSearch();
        }

        private void OnTypeChanged(object sender, EventArgs e)
        {
            if (!this.searchReady || this.linkApplying)
            {
                return;
            }

            this.CancelLink();
            this.QueueCandidates();
        }

        private void OnCreateDateCheckedChanged(object sender, EventArgs e)
        {
            bool useRange = this.chkCreateDate.Checked;
            this.dtpCreate.Enabled = useRange;

            if (useRange && this.dtpCreate.FromDate == null && this.dtpCreate.ToDate == null)
            {
                DateTime today = DateTime.Today;
                this.dtpCreate.SetRange(today.AddMonths(-1), today);
            }

            if (this.searchReady && !this.linkApplying)
            {
                this.CancelLink();
                this.QueueCandidates();
            }
        }

        private void OnCreateRangeChanged(object sender, EventArgs e)
        {
            if (!this.searchReady || this.linkApplying)
            {
                return;
            }

            this.CancelLink();

            if (this.chkCreateDate.Checked && this.dtpCreate.FromDate == null && this.dtpCreate.ToDate == null)
            {
                this.chkCreateDate.Checked = false;
                return;
            }

            this.QueueCandidates();
        }

        private void QueueCandidates()
        {
            this.Debounce(channelCandidateQueue, 250, new MethodInvoker(this.LoadCandidates));
        }

        private bool UseCreateRange()
        {
            return this.chkCreateDate.Checked;
        }

        private string CreateFromText()
        {
            return this.UseCreateRange() ? LotManagementPresenter.DateText(this.dtpCreate.FromDate) : string.Empty;
        }

        private string CreateToText()
        {
            return this.UseCreateRange() ? LotManagementPresenter.DateText(this.dtpCreate.ToDate) : string.Empty;
        }

        private void WatchCandidateText(ModernComboBox combo, System.Windows.Controls.TextChangedEventHandler handler)
        {
            if (combo.Child != null)
            {
                combo.Child.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, handler, true);
            }
        }

        private void OnLotIdTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!this.candidateBinding)
            {
                this.CancelLink();
                this.Debounce(channelSerialNoFilter, 300, new MethodInvoker(this.ApplyLotIdChange));
            }
        }

        private void OnSerialNoTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!this.candidateBinding)
            {
                this.CancelLink();
                this.Debounce(channelLotIdFilter, 300, new MethodInvoker(this.ApplySerialNoChange));
            }
        }

        private void ApplyLotIdChange()
        {
            string lotId = this.cboLotId.Text.Trim();
            string reqSerialNo = this.cboSerialNo.Text.Trim();

            if ((lotId.Length == 0 && reqSerialNo.Length > 0)
                    || !LotManagementPresenter.BelongsTo(this.candidateData, lotId, reqSerialNo))
            {
                this.SetCandidateText(this.cboSerialNo, string.Empty);
            }

            this.BindSerialNoCandidates();
            this.SearchIfPicksChanged();
        }

        private void ApplySerialNoChange()
        {
            string lotId = LotManagementPresenter.LotIdOf(this.candidateData, this.cboSerialNo.Text.Trim());

            if (lotId.Length > 0 && !string.Equals(lotId, this.cboLotId.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                this.SetCandidateText(this.cboLotId, lotId);
            }

            this.BindLotIdCandidates();
            this.SearchIfPicksChanged();
        }

        private void SearchIfPicksChanged()
        {
            string key = this.SelectedLotIdValue() + "|" + this.SelectedSerialNoValue();

            if (key == this.appliedPickerKey)
            {
                return;
            }

            this.appliedPickerKey = key;
            this.ExecuteSearch(true);
        }

        private string SelectedLotIdValue()
        {
            return LotManagementPresenter.CandidateValue(
                    this.cboLotId.DataSource as DataTable, Schemas.Lot.LotId.Name, this.cboLotId.Text.Trim());
        }

        private string SelectedSerialNoValue()
        {
            return LotManagementPresenter.CandidateValue(
                    this.cboSerialNo.DataSource as DataTable, Schemas.Lot.ReqSerialNo.Name, this.cboSerialNo.Text.Trim());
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

        private async void LoadCandidates()
        {
            string subProdTyp = this.SelectedSubProdTyp();
            string fromDate = this.CreateFromText();
            string toDate = this.CreateToText();
            string key = subProdTyp + "|" + fromDate + "|" + toDate;

            if (this.candidateKey == key)
            {
                this.RestoreDroppedList();
                return;
            }

            this.candidateKey = key;
            this.ClearCandidateText();
            this.RestoreDroppedList();

            LoadOutcome<DataTable> outcome = await this.FetchAsync(
                    channelCandidates,
                    () => this.GetLotCandidates(RequestParameters.Of(
                            Schemas.Lot.SubProdTyp, subProdTyp,
                            Schemas.Criteria.CrtFromDt, fromDate,
                            Schemas.Criteria.CrtToDt, toDate)),
                    true);

            if (!outcome.IsCurrent)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.candidateKey = null;
                return;
            }

            this.candidateData = outcome.Value;
            this.loadedCandidateKey = key;
            this.BindLotIdCandidates();
            this.BindSerialNoCandidates();
        }

        private void ClearCandidateText()
        {
            this.CancelDebounce(channelLotIdFilter);
            this.CancelDebounce(channelSerialNoFilter);
            this.candidateBinding = true;

            try
            {
                this.cboLotId.SelectedIndex = -1;
                this.cboLotId.Text = string.Empty;
                this.cboSerialNo.SelectedIndex = -1;
                this.cboSerialNo.Text = string.Empty;
                this.appliedPickerKey = "|";
            }
            finally
            {
                this.candidateBinding = false;
            }
        }

        private void BindLotIdCandidates()
        {
            this.BindCandidates(this.cboLotId,
                    LotManagementPresenter.LotIdCandidates(this.candidateData, this.cboSerialNo.Text.Trim()));
        }

        private void BindSerialNoCandidates()
        {
            this.BindCandidates(this.cboSerialNo,
                    LotManagementPresenter.ReqSerialNoCandidates(this.candidateData, this.cboLotId.Text.Trim()));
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

        private string SelectedSubProdTyp()
        {
            DataRowView selected = this.cboType.SelectedItem as DataRowView;

            if (selected == null || !string.Equals(this.cboType.Text,
                    TableHelper.CellText(selected.Row, this.cboType.DisplayMember), StringComparison.Ordinal))
            {
                return string.Empty;
            }

            return TableHelper.CellText(selected.Row, this.cboType.ValueMember).Trim();
        }

        private string SelectedLotId()
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;

            return lot == null ? string.Empty : LotManagementPresenter.Id(lot.Row);
        }

        private async void ExecuteSearch(bool silent = false, string focusLotId = null, string linkedLotId = null)
        {
            string subProdTyp = this.SelectedSubProdTyp();
            this.newItems.BeginQuery();
            bool useRange = this.UseCreateRange();
            string fromDate = this.CreateFromText();
            string toDate = this.CreateToText();
            string lotId = this.SelectedLotIdValue();
            string reqSerialNo = this.SelectedSerialNoValue();
            string keepLotId = this.SelectedLotId();
            int selectionVersion = this.lotSelectionVersion;
            int linkAt = this.linkVersion;
            int searchAt = ++this.listSearchVersion;
            this.linkedListPending = linkedLotId != null;
            this.linkedListDropped = false;

            IDisposable busy = silent ? null : this.Busy("Loading lots...", useRange ? fromDate + " ~ " + toDate : "All dates");
            this.linkedListBusy = linkedLotId != null ? busy : null;

            LoadOutcome<DataTable> outcome;

            try
            {
                outcome = await this.FetchAsync(
                        channelLots,
                        () => this.GetLots(RequestParameters.Of(
                                Schemas.Lot.SubProdTyp, subProdTyp,
                                Schemas.Criteria.CrtFromDt, fromDate,
                                Schemas.Criteria.CrtToDt, toDate,
                                Schemas.Lot.LotId, lotId,
                                Schemas.Lot.ReqSerialNo, reqSerialNo)),
                        silent);
            }
            finally
            {
                if (busy != null)
                {
                    if (this.linkedListBusy == busy)
                    {
                        this.linkedListBusy = null;
                    }

                    busy.Dispose();
                }
            }

            if (this.listSearchVersion == searchAt)
            {
                this.linkedListPending = false;
            }

            if (!outcome.IsCurrent)
            {
                return;
            }

            if (outcome.Failure != null)
            {
                this.RefreshActionStates();
                this.AnnounceMissingLot();
                this.AnnounceLinkFailure(!silent);
                return;
            }

            this.newItemCriteria = NewItemTracker.Criteria(NewItemTracker.SelectionSet(subProdTyp), fromDate, toDate, lotId, reqSerialNo);
            bool selectNewItems = true;

            if (this.lotSelectionVersion != selectionVersion)
            {
                keepLotId = this.SelectedLotId();
                focusLotId = null;
                selectNewItems = false;
            }

            if (linkedLotId != null && this.linkVersion == linkAt)
            {
                this.BindLinkedLot(outcome.Value, linkedLotId, silent);
                this.AnnounceLinkFailure(false);
                return;
            }

            this.BindLots(outcome.Value, keepLotId, silent, focusLotId, selectNewItems);
            this.AnnounceMissingLot();
            this.AnnounceLinkFailure(false);
        }

        private void BindLots(DataTable lots, string keepLotId, bool silent, string createdId = null,
                bool selectNewItems = true, bool selectNone = false)
        {
            DataTable canonical = CopyOf(lots);
            this.newItems.BeginQuery();
            this.lotData = this.newItems.Accept(canonical, Schemas.Lot.RowKey, this.newItemCriteria);
            this.gridLots.RowKeyMember = Schemas.Lot.RowKey;
            LotColumns(this.lotData).Apply(this.gridLots);
            LotFields(canonical).Apply(this.fieldInfo);
            string selectId = selectNone ? string.Empty : LotManagementPresenter.SelectionAfterBind(canonical, keepLotId);

            this.CountActionFilter(this.cboActionFilter, this.lotData);
            this.ShowLots(selectId, createdId, selectNewItems);

            this.lotCard.TitleRightText = this.lotData == null
                    ? string.Empty
                    : this.lotData.Rows.Count.ToString("N0") + " lots";

            this.ApplyLotSelection(silent);
        }

        private void ShowLots(string selectId, string createdId, bool selectNewItems)
        {
            DataTable shown = this.FilterActionRows(this.cboActionFilter, this.lotData);

            this.gridBinding = true;

            try
            {
                this.boundLots = shown;
                this.gridLots.FilterValueSource = object.ReferenceEquals(shown, this.lotData) ? null : this.lotData;
                this.gridLots.DataSource = shown;
                this.gridLots.SelectedIndex = -1;
                this.SelectLot(selectId);
                NewItemTint.Bind(this.gridLots, this.newItems, Schemas.Lot.RowKey, createdId, selectNewItems);
            }
            finally
            {
                this.gridBinding = false;
            }
        }

        private void OnActionFilterChanged()
        {
            if (this.lotData == null || this.linkApplying)
            {
                return;
            }

            string previousId = this.SelectedLotId();
            this.ShowLots(LotManagementPresenter.SelectionAfterBind(this.lotData, previousId), null, false);

            if (this.SelectedLotId() != previousId)
            {
                this.OnLotSelectionChanged(this.gridLots, EventArgs.Empty);
            }
        }

        private static List<ActionRuleGroup> CandidateActions()
        {
            List<ActionRuleGroup> actions = new List<ActionRuleGroup>();
            AddCandidateActions(actions, LotManagementPresenter.CreateActions);
            AddCandidateActions(actions, LotManagementPresenter.HoldActions);
            AddCandidateActions(actions, LotManagementPresenter.ChangeSpecActions);
            AddCandidateActions(actions, LotManagementPresenter.ScrapActions);
            return actions;
        }

        private static void AddCandidateActions(List<ActionRuleGroup> actions, IList<LotAction> source)
        {
            foreach (LotAction action in source)
            {
                ActionRule[] rules = RulesFor(action.Key);

                if (rules == null)
                {
                    continue;
                }

                List<ActionRule> all = new List<ActionRule>(CommonRules);
                all.AddRange(rules);
                actions.Add(new ActionRuleGroup(action.Key, action.Label, all.ToArray(), false));
            }
        }

        private void SelectLot(string lotId)
        {
            if (this.boundLots == null || lotId.Length == 0)
            {
                return;
            }

            DataRowView first = null;
            foreach (DataRowView row in this.boundLots.DefaultView)
            {
                if (LotManagementPresenter.Id(row.Row).Length == 0)
                {
                    continue;
                }
                if (first == null)
                {
                    first = row;
                }
                if (LotManagementPresenter.Id(row.Row) == lotId)
                {
                    this.gridLots.SelectedItem = row;
                    return;
                }
            }
            this.gridLots.SelectedItem = first;
        }

        private void OnLotSelectionChanged(object sender, EventArgs e)
        {
            if (this.gridBinding)
            {
                return;
            }

            this.CancelLink();
            this.lotSelectionVersion++;
            this.ApplyLotSelection(false);
            this.RestoreDroppedList();
        }

        private void ApplyLotSelection(bool silent)
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;

            if (lot == null)
            {
                this.fieldInfo.ClearValues();
                this.ClearDependents();
                this.RefreshActionStates();
                return;
            }

            string lotId = LotManagementPresenter.Id(lot.Row);

            this.fieldInfo.SetRow(lot.Row);
            this.ApplyWaferSubProdTyp(LotManagementPresenter.Type(lot.Row));

            bool loadable = this.lotData != null && lotId.Length > 0;

            if (loadable)
            {
                this.InvalidateDependents();
            }
            else
            {
                this.ClearDependents();
            }

            this.RefreshActionStates();
            this.pageLotHistory.Text = lotHistoryTitle + " — " + lotId;
            this.ApplyWaferCardTitle();

            if (loadable)
            {
                this.LoadDependents(lot.Row, silent);
            }
        }

        private void ApplyWaferSubProdTyp(string subProdTyp)
        {
            if (this.waferSubProdTyp == subProdTyp)
            {
                return;
            }

            this.waferSubProdTyp = subProdTyp;
            string caption = LotManagementPresenter.SubProdTypeCaption(subProdTyp);
            this.waferBusy.Message = "Loading " + caption + "...";
            this.gridWafers.EmptyText = "No " + caption;
            this.gridWaferHistory.EmptyText = "No " + caption + " history";
            this.gridWafers.StatusCountFormat = "{0:N0} " + caption;
            this.waferCard.Text = LotManagementPresenter.WaferListTitle(subProdTyp);
            this.ApplyWaferCardTitle();
            this.pageWaferHistory.Text = LotManagementPresenter.WaferHistoryTitle(subProdTyp);
        }

        private void ApplyWaferCardTitle()
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;
            string title = LotManagementPresenter.WaferListTitle(this.waferSubProdTyp);
            this.waferCard.Text = lot == null ? title : title + " — " + LotManagementPresenter.Id(lot.Row);
        }

        private void InvalidateDependents()
        {
            this.InvalidateChannel(channelWafers);
            this.InvalidateChannel(channelLotHistory);
            this.InvalidateChannel(channelWaferHistory);
        }

        private void ClearDependents()
        {
            this.waferCover.Reset();
            this.historyCover.Reset();
            this.InvalidateChannel(channelWafers);
            this.InvalidateChannel(channelLotHistory);
            this.InvalidateChannel(channelWaferHistory);

            this.waferData = null;
            this.gridWafers.DataSource = null;
            this.lotHistoryData = null;
            this.gridLotHistory.DataSource = null;
            this.waferHistoryData = null;
            this.gridWaferHistory.DataSource = null;
            this.pageLotHistory.Text = lotHistoryTitle;
            this.waferCard.Text = LotManagementPresenter.WaferListTitle(this.waferSubProdTyp);
            this.pageWaferHistory.Text = LotManagementPresenter.WaferHistoryTitle(this.waferSubProdTyp);
        }

        private void LoadDependents(DataRow lot, bool silent)
        {
            string lotId = LotManagementPresenter.Id(lot);
            this.LoadDependent(channelWafers, () => this.GetWafers(lot), table => this.BindWafers(table, silent), silent, this.waferCover);
            this.LoadDependent(channelLotHistory, () => this.GetLotHistory(lot),
                    table => this.BindLotHistory(table, NewItemTracker.Criteria(lotId)), silent, this.historyCover);
        }

        private async void LoadDependent(
                string channel, Func<DataTable> request, Action<DataTable> bind, bool silent, DependentCover cover)
        {
            cover.Begin();
            LoadOutcome<DataTable> outcome;

            try
            {
                outcome = await this.FetchAsync(channel, request, silent);
            }
            finally
            {
                cover.End();
            }

            if (!outcome.IsCurrent)
            {
                return;
            }

            bind(outcome.Failure != null ? null : outcome.Value);
        }

        private void BindWafers(DataTable wafers, bool silent)
        {
            this.waferData = CopyOf(wafers);
            this.gridWafers.RowKeyMember = Schemas.Wafer.RowKey;
            WaferColumns(this.waferData, LotManagementPresenter.SubProdTypeCaption(this.waferSubProdTyp) + " Id")
                    .Apply(this.gridWafers);
            this.waferBinding = true;
            try
            {
                this.gridWafers.DataSource = this.waferData;
                this.gridWafers.SelectedIndex = -1;
                if (this.waferData != null)
                {
                    foreach (DataRowView row in this.waferData.DefaultView)
                    {
                        if (TableHelper.CellText(row.Row, Schemas.Wafer.WfId.Name).Trim().Length > 0)
                        {
                            this.gridWafers.SelectedItem = row;
                            break;
                        }
                    }
                }
            }
            finally
            {
                this.waferBinding = false;
            }
            this.ApplyWaferSelection(silent);
        }

        private void BindLotHistory(DataTable history, string criteria)
        {
            this.lotHistoryData = this.lotHistoryNewItems.Accept(history, this.gridLotHistory.RowKeyMember, criteria);

            LotHistoryColumns(this.lotHistoryData).Bind(this.gridLotHistory);
            NewItemTint.Bind(this.gridLotHistory, this.lotHistoryNewItems, this.gridLotHistory.RowKeyMember);
        }

        private void BindWaferHistory(DataTable history, string criteria)
        {
            this.waferHistoryData = this.waferHistoryNewItems.Accept(history, this.gridWaferHistory.RowKeyMember, criteria);
            JudgeHistoryColors.Mark(this.waferHistoryData);

            WaferHistoryColumns(this.waferHistoryData, LotManagementPresenter.SubProdTypeCaption(this.waferSubProdTyp) + " Id")
                    .Bind(this.gridWaferHistory);
            NewItemTint.Bind(this.gridWaferHistory, this.waferHistoryNewItems, this.gridWaferHistory.RowKeyMember);
        }

        private void OnWaferSelectionChanged(object sender, EventArgs e)
        {
            if (this.waferBinding)
            {
                return;
            }
            this.Debounce(channelWaferHistory, waferSelectionDelay, new MethodInvoker(delegate { this.ApplyWaferSelection(false); }));
        }

        private void ApplyWaferSelection(bool silent)
        {
            this.CancelDebounce(channelWaferHistory);

            DataRowView lot = this.gridLots.SelectedItem as DataRowView;
            DataRowView wafer = this.gridWafers.SelectedItem as DataRowView;
            string waferId = wafer == null ? string.Empty : TableHelper.CellText(wafer.Row, Schemas.Wafer.WfId.Name).Trim();

            if (lot == null || LotManagementPresenter.Id(lot.Row).Length == 0 || waferId.Length == 0
                    || this.lotData == null || this.waferData == null)
            {
                this.InvalidateChannel(channelWaferHistory);
                this.waferHistoryData = null;
                this.gridWaferHistory.DataSource = null;
                this.pageWaferHistory.Text = LotManagementPresenter.WaferHistoryTitle(this.waferSubProdTyp);
                return;
            }

            string lotId = LotManagementPresenter.Id(lot.Row);

            this.pageWaferHistory.Text = LotManagementPresenter.WaferHistoryTitle(this.waferSubProdTyp) + " — " + waferId;
            DataRow lotRow = lot.Row;
            DataRow waferRow = wafer.Row;
            this.LoadDependent(
                    channelWaferHistory,
                    () => this.GetWaferHistory(lotRow, waferRow),
                    table => this.BindWaferHistory(table, NewItemTracker.Criteria(lotId, waferId)), silent, this.historyCover);
        }

        private void ConfigureActionDropDown(ModernDropDownButton dropDown)
        {
            dropDown.DisplayMember = LotManagementPresenter.MenuLabelColumn;
            dropDown.ValueMember = LotManagementPresenter.MenuValueColumn;
            dropDown.EnabledMember = LotManagementPresenter.MenuEnabledColumn;
            dropDown.GlyphMember = LotManagementPresenter.MenuGlyphColumn;
            dropDown.AccentTextMember = LotManagementPresenter.MenuAccentColumn;
            dropDown.IconGlyph = MenuGlyphs.For(dropDown.Text);
        }

        private void RefreshActionStates()
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;
            DataRow row = lot == null || !this.newItems.ActionsReady ? null : lot.Row;

            this.ddbCreate.DataSource = LotManagementPresenter.BuildGatedMenuTable(LotManagementPresenter.CreateActions, key => this.ActionEnabled(key, row));
            this.RefreshActionDropDown(this.ddbHold, LotManagementPresenter.HoldActions, row);
            this.RefreshActionDropDown(this.ddbChangeSpec, LotManagementPresenter.ChangeSpecActions, row);
            this.RefreshActionDropDown(this.ddbScrap, LotManagementPresenter.ScrapActions, row);

            this.lblTarget.Text = LotManagementPresenter.StatusLineText(row);
        }

        private void RefreshActionDropDown(ModernDropDownButton dropDown, IList<LotAction> actions, DataRow row)
        {
            dropDown.DataSource = LotManagementPresenter.BuildGatedMenuTable(actions, key => this.ActionEnabled(key, row));
            dropDown.Enabled = this.newItems.ActionsReady && row != null;
        }

        private void OnActionClicked(object sender, DropDownItemClickedEventArgs e)
        {
            this.ExecuteAction(e.Value as string);
        }

        private void ExecuteAction(string key)
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;
            DataRow row = lot == null ? null : lot.Row;

            if (!LotManagementPresenter.IsActionKey(key) || !this.ActionEnabled(key, row)
                    || (key != LotManagementPresenter.ActionCreateWafer && !this.CanProcess(key, LotManagementPresenter.Id(row))))
            {
                return;
            }

            switch (key)
            {
                case LotManagementPresenter.ActionCreateWafer:
                    this.ShowCreateWaferDialog();
                    break;

                case LotManagementPresenter.ActionCreateChip:
                case LotManagementPresenter.ActionCreateLamella:
                    this.ExecuteCreateChild(row, LotManagementPresenter.ChildTypeOf(key));
                    break;

                case LotManagementPresenter.ActionHold:
                    this.ExecuteHold(row);
                    break;

                case LotManagementPresenter.ActionNotOnHold:
                    this.ExecuteNotOnHold(row);
                    break;

                case LotManagementPresenter.ActionChangeSpec:
                    this.ShowChangeSpecDialog(row);
                    break;

                case LotManagementPresenter.ActionScrap:
                    this.ExecuteScrap(row);
                    break;

                case LotManagementPresenter.ActionChangeSpecCancel:
                    this.ExecuteChangeSpecCancel(row);
                    break;

                case LotManagementPresenter.ActionScrapCancel:
                    this.ExecuteScrapCancel(row);
                    break;
            }
        }

        private void OnInfoLinkClick(object sender, ModernFieldLinkClickEventArgs e)
        {
            if (e.Member == ReqSerialNoColumn)
            {
                this.ShowRequestInfo(e.Value);
            }
        }

        private void ShowCreateWaferDialog()
        {
            using (LotCreateWaferDialogForm dialog = new LotCreateWaferDialogForm())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                this.ShowToast(
                        dialog.CreatedMessage.Length > 0
                                ? dialog.CreatedMessage
                                : "Lot " + dialog.CreatedLotId + " created.",
                        ToastKind.Success);
                this.ExecuteSearch(true, dialog.CreatedLotId);
            }
        }

        private async void ExecuteCreateChild(DataRow lot, string childType)
        {
            string parentLotId = LotManagementPresenter.Id(lot);
            string key = childType == Schemas.Lot.SubProdTyp.Chip.Value ? LotManagementPresenter.ActionCreateChip : LotManagementPresenter.ActionCreateLamella;
            LoadOutcome<DataTable> outcome = await this.FetchAsync(channelTrays, () => this.GetTrays());

            if (!outcome.IsCurrent || outcome.Failure != null || !this.CanProcess(key, parentLotId))
            {
                return;
            }

            JudgeKind kind = childType == Schemas.Lot.SubProdTyp.Chip.Value ? JudgeKind.Chip : JudgeKind.Lamella;
            if (outcome.Value == null)
            {
                this.ShowErrorMessage(
                        "Create " + childType + " Lot",
                        "The tray list could not be used. Try again, or contact support.",
                        "Tray list — the response has no table");
                return;
            }

            this.CreateChildWithJudge(childType, parentLotId, TrayRoom.EmptyOnly(outcome.Value, kind));
        }

        private void ExecuteHold(DataRow lot)
        {
            this.OpenHoldDialog(lot, false);
        }

        private void ExecuteNotOnHold(DataRow lot)
        {
            this.OpenHoldDialog(lot, true);
        }

        protected virtual void OpenHoldDialog(DataRow lot, bool releaseMode)
        {
            lot = ActionRows.Copy(lot);
            using (LotHoldDialogForm dialog = new LotHoldDialogForm(lot, releaseMode))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
                if (releaseMode)
                {
                    this.ProcessNotOnHold(lot, dialog.ReasonCode, dialog.EngrUserId, dialog.Description);
                }
                else
                {
                    this.ProcessHold(lot, dialog.ReasonCode, dialog.EngrUserId, dialog.Description);
                }
            }
        }

        private void ShowChangeSpecDialog(DataRow lot)
        {
            lot = ActionRows.Copy(lot);
            using (ChangeSpecDialogForm dialog = new ChangeSpecDialogForm(lot))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    this.ProcessChangeSpec(lot, dialog.ProdId, dialog.FlowId, dialog.OperId, dialog.Description);
                }
            }
        }

        private void ExecuteScrap(DataRow lot)
        {
            this.OpenScrapDialog(lot);
        }

        protected virtual void OpenScrapDialog(DataRow lot)
        {
            lot = ActionRows.Copy(lot);
            string idCaption = LotManagementPresenter.SubProdTypeCaption(this.waferSubProdTyp) + " Id";
            using (LotScrapDialogForm dialog = new LotScrapDialogForm(lot, ScrapCandidates(this.waferData), idCaption))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    this.ProcessScrap(lot, dialog.ReasonCode, dialog.WaferIds, dialog.Description);
                }
            }
        }

        private void CreateChildWithJudge(string childType, string parentLotId, DataTable trays)
        {
            string key = childType == Schemas.Lot.SubProdTyp.Chip.Value ? LotManagementPresenter.ActionCreateChip : LotManagementPresenter.ActionCreateLamella;
            DataRow parent = ActionRows.Copy(FindLotRow(this.lotData, parentLotId));
            JudgeDialogOptions judgeOptions = new JudgeDialogOptions();
            judgeOptions.Title = "Create " + childType + " Lot — " + parentLotId;
            judgeOptions.OkText = "Create";
            judgeOptions.Kind = childType == Schemas.Lot.SubProdTyp.Chip.Value ? JudgeKind.Chip : JudgeKind.Lamella;
            judgeOptions.GoalDurableId = string.Empty;
            judgeOptions.Targets = trays;
            judgeOptions.TargetMember = Schemas.Durable.ValueField.Name;
            judgeOptions.ReqSerialNo = parent == null ? string.Empty : Schemas.Lot.ReqSerialNo.Text(parent);
            judgeOptions.ShowDescription = true;
            judgeOptions.DefaultDescription = childType == Schemas.Lot.SubProdTyp.Chip.Value
                    ? DefaultDescriptions.CreateChip
                    : DefaultDescriptions.CreateLamella;
            judgeOptions.Source = parent;
            judgeOptions.SourceCaption = "Lot Info";
            judgeOptions.SourceFields = ChildLotSourceFields(parent);

            JudgeDialogResult judged = this.OpenJudgeDialog(judgeOptions);

            if (judged == null)
            {
                return;
            }

            string judgedTrayId = judged.GoalDurableId;

            if (ResponseColumns.IsBlank(judgedTrayId))
            {
                return;
            }

            RequestParameters parameters = RequestParameters.Of(
                    Schemas.Durable.DurableId, judgedTrayId,
                    Schemas.Criteria.Description, judged.Description,
                    Schemas.Criteria.JudgeResults, JudgeResultJson.ToJson(judged.Rows));
            Func<DataActionResult> call = childType == Schemas.Lot.SubProdTyp.Chip.Value
                    ? (Func<DataActionResult>)(() => this.CreateChipLot(parent, parameters))
                    : () => this.CreateLamellaLot(parent, parameters);

            this.Process(
                    key, parentLotId, call,
                    "Creating " + childType + " lot from " + parentLotId + "…",
                    reply => this.ExecuteSearch(true));
        }

        private static DataRow FindLotRow(DataTable lots, string lotId)
        {
            if (lots == null)
            {
                return null;
            }

            foreach (DataRow row in lots.Rows)
            {
                if (row.RowState != DataRowState.Deleted && Schemas.Lot.LotId.Text(row) == (lotId ?? string.Empty).Trim())
                {
                    return row;
                }
            }

            return null;
        }

        protected virtual JudgeDialogResult OpenJudgeDialog(JudgeDialogOptions options)
        {
            using (JudgeDialogForm dialog = new JudgeDialogForm(options))
            {
                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Result : null;
            }
        }

        private void ProcessChangeSpec(
                DataRow lot, string prodId, string flowId, string operId, string description)
        {
            string lotId = LotManagementPresenter.Id(lot);
            if (string.IsNullOrWhiteSpace(prodId) || string.IsNullOrWhiteSpace(flowId) || string.IsNullOrWhiteSpace(operId))
            {
                this.ShowWarningMessage("Select Prod Id, Flow Id and Oper Id.");
                return;
            }

            RequestParameters parameters = RequestParameters.Of(
                    Schemas.Lot.ProdId, prodId, Schemas.Lot.FlowId, flowId, Schemas.Lot.OperId, operId,
                    Schemas.Criteria.Description, description);
            this.Process(
                    LotManagementPresenter.ActionChangeSpec, lotId,
                    () => this.ChangeSpecLot(lot, parameters),
                    "Changing spec of " + lotId + "…",
                    reply => this.ExecuteSearch(true));
        }

        private static bool HoldInputComplete(string lotId, string code, string engrUserId)
        {
            return !string.IsNullOrWhiteSpace(lotId) && !string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(engrUserId);
        }

        private void ProcessHold(DataRow lot, string holdCode, string engrUserId, string description)
        {
            string lotId = LotManagementPresenter.Id(lot);
            if (!HoldInputComplete(lotId, holdCode, engrUserId)) { return; }
            RequestParameters parameters = HoldParameters(holdCode, engrUserId, description);
            this.Process(LotManagementPresenter.ActionHold, lotId,
                    () => this.HoldLot(lot, parameters),
                    "Holding " + lotId + "…", reply => this.ExecuteSearch(true));
        }

        private void ProcessNotOnHold(DataRow lot, string releaseCode, string engrUserId, string description)
        {
            string lotId = LotManagementPresenter.Id(lot);
            if (!HoldInputComplete(lotId, releaseCode, engrUserId)) { return; }
            RequestParameters parameters = HoldParameters(releaseCode, engrUserId, description);
            this.Process(LotManagementPresenter.ActionNotOnHold, lotId,
                    () => this.NotOnHoldLot(lot, parameters),
                    "Setting " + lotId + " to NotOnHold…", reply => this.ExecuteSearch(true));
        }

        private static RequestParameters HoldParameters(string reasonCode, string engrUserId, string description)
        {
            return RequestParameters.Of(
                    Schemas.ReasonCode.ReasonCd, reasonCode,
                    Schemas.User.UserId, engrUserId,
                    Schemas.Criteria.Description, description);
        }

        private void ExecuteChangeSpecCancel(DataRow lot)
        {
            using (ChangeSpecDialogForm dialog = new ChangeSpecDialogForm(lot, true))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    RequestParameters parameters = RequestParameters.Of(Schemas.Criteria.Description, dialog.Description);
                    this.ProcessCancel(LotManagementPresenter.ActionChangeSpecCancel, lot,
                            () => this.CancelChangeSpecLot(lot, parameters), "Cancelling the spec change of ");
                }
            }
        }

        private void ExecuteScrapCancel(DataRow lot)
        {
            string idCaption = LotManagementPresenter.SubProdTypeCaption(this.waferSubProdTyp) + " Id";

            using (LotScrapDialogForm dialog = new LotScrapDialogForm(lot, null, idCaption, true))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    RequestParameters parameters = RequestParameters.Of(Schemas.Criteria.Description, dialog.Description);
                    this.ProcessCancel(LotManagementPresenter.ActionScrapCancel, lot,
                            () => this.CancelScrapLot(lot, parameters), "Cancelling the scrap of ");
                }
            }
        }

        private void ProcessCancel(string key, DataRow lot, Func<DataActionResult> call, string busyPrefix)
        {
            string lotId = LotManagementPresenter.Id(lot);
            this.Process(key, lotId, call, busyPrefix + lotId + "…", reply => this.ExecuteSearch(true));
        }

        private void ProcessScrap(DataRow lot, string scrapCode, string[] waferIds, string description)
        {
            string lotId = LotManagementPresenter.Id(lot);
            string[] targets = waferIds ?? new string[0];
            RequestParameters parameters = RequestParameters.Of(
                    Schemas.Criteria.WfIds, string.Join(",", targets),
                    Schemas.ReasonCode.ReasonCd, scrapCode,
                    Schemas.Criteria.Description, description);
            this.Process(
                    LotManagementPresenter.ActionScrap, lotId,
                    () => this.ScrapLot(lot, parameters),
                    targets.Length == 0 ? "Scrapping " + lotId + "…" : "Scrapping " + targets.Length + " of " + lotId + "…",
                    reply => this.ExecuteSearch(true));
        }

        private void Process(string key, string lotId, Func<DataActionResult> call, string busyText, Action<DataActionResult> refresh)
        {
            if (!this.CanProcess(key, lotId))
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
                        refresh(reply);
                    },
                    busyText);
        }

        private void PopulateMenu()
        {
            this.menuLot.Items.Clear();
            this.AppendMenuGroup(this.ddbCreate.Text, LotManagementPresenter.CreateActions);
            this.AppendMenuGroup(this.ddbHold.Text, LotManagementPresenter.HoldActions);
            this.AppendMenuGroup(this.ddbChangeSpec.Text, LotManagementPresenter.ChangeSpecActions);
            this.AppendMenuGroup(this.ddbScrap.Text, LotManagementPresenter.ScrapActions);
        }

        private void AppendMenuGroup(string groupText, IList<LotAction> actions)
        {
            ToolStripMenuItem group = MenuGlyphs.CreateItem(groupText);
            group.DropDown.Renderer = this.menuLot.Renderer;

            foreach (LotAction action in actions)
            {
                group.DropDownItems.Add(this.CreateMenuItem(action));
            }

            this.menuLot.Items.Add(group);
        }

        private ToolStripMenuItem CreateMenuItem(LotAction action)
        {
            ToolStripMenuItem item = MenuGlyphs.CreateItem(action.Label);
            item.Tag = action.Key;
            item.Click += this.OnLotMenuItemClick;
            return item;
        }

        private void OnMenuLotOpening(object sender, CancelEventArgs e)
        {
            DataRowView lot = this.gridLots.SelectedItem as DataRowView;
            DataRow row = lot == null ? null : lot.Row;

            foreach (object entry in this.menuLot.Items)
            {
                ToolStripMenuItem group = entry as ToolStripMenuItem;

                if (group == null)
                {
                    continue;
                }

                foreach (object child in group.DropDownItems)
                {
                    ToolStripMenuItem item = child as ToolStripMenuItem;
                    string key = item == null ? null : item.Tag as string;

                    if (key != null && LotManagementPresenter.IsActionKey(key))
                    {
                        ApplyActionReason(item, this.ActionReason(key, row));
                    }
                }
            }
        }

        private void OnLotMenuItemClick(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            if (item != null)
            {
                this.ExecuteAction(item.Tag as string);
            }
        }
        private bool ActionEnabled(string key, DataRow lot)
        {
            return this.ActionReason(key, lot) == null;
        }
        private string ActionReason(string key, DataRow lot)
        {
            return LotActionReason(key, lot, this.newItems.ActionsReady);
        }
        private static DataRow FindRow(DataTable table, string keyColumn, string wanted)
        {
            if (table == null || string.IsNullOrEmpty(keyColumn)
                    || !table.Columns.Contains(keyColumn))
            {
                return null;
            }

            string key = (wanted ?? string.Empty).Trim();

            if (key.Length == 0)
            {
                return null;
            }

            foreach (DataRow row in table.Rows)
            {
                if (row.RowState == DataRowState.Deleted || row.RowState == DataRowState.Detached)
                {
                    continue;
                }
                if (string.Equals(TableHelper.CellText(row, keyColumn).Trim(), key, StringComparison.Ordinal))
                {
                    return row;
                }
            }

            return null;
        }
        private bool CanProcess(string key, string lotId)
        {
            if (!this.newItems.ActionsReady || this.lotData == null || string.IsNullOrWhiteSpace(lotId))
            {
                return false;
            }
            DataRow target = FindRow(this.lotData, Schemas.Lot.RowKey, lotId);
            return target != null && this.ActionReason(key, target) == null;
        }

        private static DataTable CopyOf(DataTable incoming)
        {
            return incoming == null ? null : incoming.Copy();
        }
    }
}
