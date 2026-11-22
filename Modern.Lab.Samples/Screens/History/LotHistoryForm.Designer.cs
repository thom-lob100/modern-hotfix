namespace Modern.Lab.Samples
{
    public partial class LotHistoryForm
    {

        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (this.components != null))
            {
                this.components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.titlePanel = new System.Windows.Forms.Panel();
            this.lblTitle = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.badgeEnv = new Modern.Lab.WinForms.Controls.Display.ModernStatusBadge();
            this.spTitle = new System.Windows.Forms.Panel();
            this.searchCard = new Modern.Lab.WinForms.Controls.Layout.ModernCardPanel();
            this.lblLotId = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.txtLotId = new Modern.Lab.WinForms.Controls.Input.ModernTextBox();
            this.btnRefresh = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.btnReset = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.spSearch = new System.Windows.Forms.Panel();
            this.mainZone = new System.Windows.Forms.Panel();
            this.rightZone = new System.Windows.Forms.Panel();
            this.gridLotHistory = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.gridWaferHistory = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.tabHistory = new Modern.Lab.WinForms.Controls.Layout.ModernTabControl();
            this.btnExcel = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.pageLotHistory = new Modern.Lab.WinForms.Controls.Layout.ModernTabPage();
            this.pageWaferHistory = new Modern.Lab.WinForms.Controls.Layout.ModernTabPage();
            this.spDetail = new System.Windows.Forms.Panel();
            this.detailCard = new Modern.Lab.WinForms.Controls.Layout.ModernGroupBox();
            this.fieldDetail = new Modern.Lab.WinForms.Controls.Display.ModernFieldList();
            this.splitMain = new Modern.Lab.WinForms.Controls.Layout.ModernSplitContainer();
            this.leftZone = new System.Windows.Forms.Panel();
            this.treeCard = new Modern.Lab.WinForms.Controls.Layout.ModernGroupBox();
            this.treeLotTree = new Modern.Lab.WinForms.Controls.Data.ModernTreeList();
            this.spWafer = new System.Windows.Forms.Splitter();
            this.waferCard = new Modern.Lab.WinForms.Controls.Layout.ModernGroupBox();
            this.gridWafers = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.titlePanel.SuspendLayout();
            this.searchCard.SuspendLayout();
            this.mainZone.SuspendLayout();
            this.rightZone.SuspendLayout();
            this.tabHistory.SuspendLayout();
            this.pageLotHistory.SuspendLayout();
            this.pageWaferHistory.SuspendLayout();
            this.detailCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.leftZone.SuspendLayout();
            this.treeCard.SuspendLayout();
            this.waferCard.SuspendLayout();
            this.SuspendLayout();
            //
            // titlePanel
            //
            this.titlePanel.Controls.Add(this.lblTitle);
            this.titlePanel.Controls.Add(this.badgeEnv);
            this.titlePanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.titlePanel.Location = new System.Drawing.Point(12, 12);
            this.titlePanel.Name = "titlePanel";
            this.titlePanel.Size = new System.Drawing.Size(1516, 28);
            this.titlePanel.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTitle.Kind = Modern.Lab.Controls.Wpf.Display.LabelKind.Title;
            this.lblTitle.Location = new System.Drawing.Point(0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(1456, 28);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Lot History";
            this.lblTitle.TitleBar = true;
            this.lblTitle.Child = null;
            //
            // badgeEnv
            //
            this.badgeEnv.Semantic = Modern.Lab.Theming.SemanticKind.Info;
            this.badgeEnv.Shape = Modern.Lab.WinForms.Controls.Display.BadgeShape.Rounded;
            this.badgeEnv.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeEnv.Location = new System.Drawing.Point(1456, 0);
            this.badgeEnv.Name = "badgeEnv";
            this.badgeEnv.Size = new System.Drawing.Size(60, 28);
            this.badgeEnv.TabIndex = 1;
            this.badgeEnv.Text = "AOS";
            this.badgeEnv.Child = null;
            //
            // spTitle
            //
            this.spTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.spTitle.Location = new System.Drawing.Point(12, 40);
            this.spTitle.Name = "spTitle";
            this.spTitle.Size = new System.Drawing.Size(1516, 8);
            this.spTitle.TabIndex = 1;
            //
            // searchCard
            //
            this.searchCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.searchCard.Controls.Add(this.lblLotId);
            this.searchCard.Controls.Add(this.txtLotId);
            this.searchCard.Controls.Add(this.btnRefresh);
            this.searchCard.Controls.Add(this.btnReset);
            this.searchCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.searchCard.Location = new System.Drawing.Point(12, 48);
            this.searchCard.Name = "searchCard";
            this.searchCard.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
            this.searchCard.Size = new System.Drawing.Size(1516, 56);
            this.searchCard.TabIndex = 2;
            //
            // lblLotId
            //
            this.lblLotId.Kind = Modern.Lab.Controls.Wpf.Display.LabelKind.Label;
            this.lblLotId.Location = new System.Drawing.Point(12, 12);
            this.lblLotId.Name = "lblLotId";
            this.lblLotId.Required = true;
            this.lblLotId.Size = new System.Drawing.Size(56, 32);
            this.lblLotId.TabIndex = 0;
            this.lblLotId.Text = "Lot Id";
            this.lblLotId.Child = null;
            //
            // txtLotId
            //
            this.txtLotId.AllowedCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-";
            this.txtLotId.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtLotId.Location = new System.Drawing.Point(72, 12);
            this.txtLotId.Name = "txtLotId";
            this.txtLotId.PlaceholderText = "Lot or Wafer Id";
            this.txtLotId.Required = true;
            this.txtLotId.Size = new System.Drawing.Size(200, 32);
            this.txtLotId.TabIndex = 1;
            this.txtLotId.EnterPressed += new System.EventHandler(this.OnRefreshClick);
            this.txtLotId.SuggestionClicked += new System.EventHandler(this.OnRefreshClick);
            this.txtLotId.TextChanged += new System.EventHandler(this.OnLotIdTextChanged);
            this.txtLotId.Child = null;
            //
            // btnRefresh
            //
            this.btnRefresh.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRefresh.BackColor = System.Drawing.Color.Transparent;
            this.btnRefresh.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnRefresh.IconGlyph = "\uE72C";
            this.btnRefresh.Location = new System.Drawing.Point(1400, 12);
            this.btnRefresh.Size = new System.Drawing.Size(104, 32);
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.TabIndex = 2;
            this.btnRefresh.Click += new System.EventHandler(this.OnRefreshClick);
            this.btnRefresh.Child = null;
            //
            // btnReset
            //
            this.btnReset.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnReset.BackColor = System.Drawing.Color.Transparent;
            this.btnReset.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReset.IconGlyph = "\uE777";
            this.btnReset.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Subtle;
            this.btnReset.Location = new System.Drawing.Point(1288, 12);
            this.btnReset.Size = new System.Drawing.Size(104, 32);
            this.btnReset.Text = "Reset";
            this.btnReset.Name = "btnReset";
            this.btnReset.TabIndex = 3;
            this.btnReset.Click += new System.EventHandler(this.OnResetClick);
            this.btnReset.Child = null;
            //
            // spSearch
            //
            this.spSearch.Dock = System.Windows.Forms.DockStyle.Top;
            this.spSearch.Location = new System.Drawing.Point(12, 104);
            this.spSearch.Name = "spSearch";
            this.spSearch.Size = new System.Drawing.Size(1516, 8);
            this.spSearch.TabIndex = 3;
            //
            // mainZone
            //
            this.mainZone.Controls.Add(this.splitMain);
            this.mainZone.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mainZone.Location = new System.Drawing.Point(12, 112);
            this.mainZone.Name = "mainZone";
            this.mainZone.Size = new System.Drawing.Size(1516, 676);
            this.mainZone.TabIndex = 4;
            //
            // rightZone
            //
            this.rightZone.Controls.Add(this.tabHistory);
            this.rightZone.Controls.Add(this.spDetail);
            this.rightZone.Controls.Add(this.detailCard);
            this.rightZone.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rightZone.Location = new System.Drawing.Point(0, 0);
            this.rightZone.Name = "rightZone";
            this.rightZone.Size = new System.Drawing.Size(1164, 676);
            this.rightZone.TabIndex = 2;
            //
            // tabHistory
            //
            this.tabHistory.Controls.Add(this.btnExcel);
            this.tabHistory.Controls.Add(this.pageLotHistory);
            this.tabHistory.Controls.Add(this.pageWaferHistory);
            this.tabHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabHistory.Location = new System.Drawing.Point(0, 208);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Size = new System.Drawing.Size(1164, 468);
            this.tabHistory.TabIndex = 5;
            //
            // btnExcel
            //
            this.btnExcel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnExcel.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Excel;
            this.btnExcel.Location = new System.Drawing.Point(1082, 3);
            this.btnExcel.Name = "btnExcel";
            this.btnExcel.Size = new System.Drawing.Size(80, 32);
            this.btnExcel.TabIndex = 6;
            this.btnExcel.Text = "Excel";
            this.btnExcel.Click += new System.EventHandler(this.OnExportClick);
            this.btnExcel.Child = null;
            //
            // pageLotHistory
            //
            this.pageLotHistory.Controls.Add(this.gridLotHistory);
            this.pageLotHistory.Location = new System.Drawing.Point(0, 40);
            this.pageLotHistory.Name = "pageLotHistory";
            this.pageLotHistory.Size = new System.Drawing.Size(1164, 390);
            this.pageLotHistory.TabIndex = 0;
            this.pageLotHistory.Text = "Lot History";
            //
            // gridLotHistory
            //
            this.gridLotHistory.AllowColumnFilters = true;
            this.gridLotHistory.AutoFitColumns = true;
            this.gridLotHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridLotHistory.EmptyText = "Search by Lot Id";
            this.gridLotHistory.ExportFileNamePrefix = "LotHistory";
            this.gridLotHistory.ExportSheetName = "Lot History";
            this.gridLotHistory.Location = new System.Drawing.Point(0, 0);
            this.gridLotHistory.Name = "gridLotHistory";
            this.gridLotHistory.ShowStatusBar = true;
            this.gridLotHistory.Size = new System.Drawing.Size(1164, 390);
            this.gridLotHistory.StatusCountFormat = "{0:N0} events";
            this.gridLotHistory.TabIndex = 0;
            this.gridLotHistory.Child = null;
            //
            // pageWaferHistory
            //
            this.pageWaferHistory.Controls.Add(this.gridWaferHistory);
            this.pageWaferHistory.Location = new System.Drawing.Point(0, 40);
            this.pageWaferHistory.Name = "pageWaferHistory";
            this.pageWaferHistory.Size = new System.Drawing.Size(1164, 390);
            this.pageWaferHistory.TabIndex = 1;
            this.pageWaferHistory.Text = "Wafer History";
            //
            // gridWaferHistory
            //
            this.gridWaferHistory.AllowColumnFilters = true;
            this.gridWaferHistory.AutoFitColumns = true;
            this.gridWaferHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridWaferHistory.EmptyText = "Select a wafer";
            this.gridWaferHistory.ExportFileNamePrefix = "WaferHistory";
            this.gridWaferHistory.ExportSheetName = "Wafer History";
            this.gridWaferHistory.Location = new System.Drawing.Point(0, 0);
            this.gridWaferHistory.Name = "gridWaferHistory";
            this.gridWaferHistory.ShowStatusBar = true;
            this.gridWaferHistory.Size = new System.Drawing.Size(1164, 390);
            this.gridWaferHistory.StatusCountFormat = "{0:N0} events";
            this.gridWaferHistory.TabIndex = 0;
            this.gridWaferHistory.Child = null;
            //
            // spDetail
            //
            this.spDetail.Dock = System.Windows.Forms.DockStyle.Top;
            this.spDetail.Location = new System.Drawing.Point(0, 200);
            this.spDetail.Name = "spDetail";
            this.spDetail.Size = new System.Drawing.Size(1164, 8);
            this.spDetail.TabIndex = 1;
            //
            // detailCard
            //
            this.detailCard.Controls.Add(this.fieldDetail);
            this.detailCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.detailCard.Location = new System.Drawing.Point(0, 0);
            this.detailCard.Name = "detailCard";
            this.detailCard.Padding = new System.Windows.Forms.Padding(12, 40, 12, 8);
            this.detailCard.Size = new System.Drawing.Size(1164, 200);
            this.detailCard.TabIndex = 0;
            this.detailCard.Text = "Lot Info";
            this.detailCard.TitleBar = true;
            //
            // fieldDetail
            //
            this.fieldDetail.Columns = 7;
            this.fieldDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.fieldDetail.Location = new System.Drawing.Point(12, 40);
            this.fieldDetail.Name = "fieldDetail";
            this.fieldDetail.Size = new System.Drawing.Size(1140, 152);
            this.fieldDetail.TabIndex = 0;
            this.fieldDetail.Child = null;
            //
            // splitMain
            //
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Location = new System.Drawing.Point(0, 0);
            this.splitMain.Name = "splitMain";
            this.splitMain.Orientation = System.Windows.Forms.Orientation.Vertical;
            //
            // splitMain.Panel1
            //
            this.splitMain.Panel1.Controls.Add(this.leftZone);
            //
            // splitMain
            //
            this.splitMain.Panel1MinSize = 240;
            //
            // splitMain.Panel2
            //
            this.splitMain.Panel2.Controls.Add(this.rightZone);
            //
            // splitMain
            //
            this.splitMain.Panel2MinSize = 480;
            this.splitMain.Size = new System.Drawing.Size(1516, 676);
            this.splitMain.SplitterDistance = 480;
            this.splitMain.TabIndex = 0;
            //
            // leftZone
            //
            this.leftZone.Controls.Add(this.treeCard);
            this.leftZone.Controls.Add(this.spWafer);
            this.leftZone.Controls.Add(this.waferCard);
            this.leftZone.Dock = System.Windows.Forms.DockStyle.Fill;
            this.leftZone.Location = new System.Drawing.Point(0, 0);
            this.leftZone.Name = "leftZone";
            this.leftZone.Size = new System.Drawing.Size(340, 676);
            this.leftZone.TabIndex = 0;
            //
            // treeCard
            //
            this.treeCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.treeCard.Controls.Add(this.treeLotTree);
            this.treeCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeCard.Location = new System.Drawing.Point(0, 0);
            this.treeCard.Name = "treeCard";
            this.treeCard.Padding = new System.Windows.Forms.Padding(8, 40, 8, 8);
            this.treeCard.Size = new System.Drawing.Size(480, 428);
            this.treeCard.TabIndex = 0;
            this.treeCard.Text = "Lot / Wafer Tree";
            //
            // treeLotTree
            //
            this.treeLotTree.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeLotTree.EmptyText = "Search by Lot Id";
            this.treeLotTree.Location = new System.Drawing.Point(8, 40);
            this.treeLotTree.Name = "treeLotTree";
            this.treeLotTree.Size = new System.Drawing.Size(324, 380);
            this.treeLotTree.TabIndex = 0;
            this.treeLotTree.TreeHeaderText = "Lot Id";
            this.treeLotTree.SelectedValueChanged += new System.EventHandler(this.OnTreeSelectionChanged);
            this.treeLotTree.Child = null;
            //
            // spWafer
            //
            this.spWafer.Cursor = System.Windows.Forms.Cursors.SizeNS;
            this.spWafer.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.spWafer.Location = new System.Drawing.Point(0, 428);
            this.spWafer.Name = "spWafer";
            this.spWafer.Size = new System.Drawing.Size(340, 8);
            this.spWafer.TabIndex = 1;
            this.spWafer.TabStop = false;
            this.spWafer.MinSize = 120;
            this.spWafer.MinExtra = 160;
            //
            // waferCard
            //
            this.waferCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.waferCard.Controls.Add(this.gridWafers);
            this.waferCard.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.waferCard.Location = new System.Drawing.Point(0, 436);
            this.waferCard.Name = "waferCard";
            this.waferCard.Padding = new System.Windows.Forms.Padding(8, 40, 8, 8);
            this.waferCard.Size = new System.Drawing.Size(340, 240);
            this.waferCard.TabIndex = 2;
            this.waferCard.Text = "Wafers";
            this.waferCard.TitleBar = true;
            //
            // gridWafers
            //
            this.gridWafers.AllowColumnFilters = true;
            this.gridWafers.AutoFitColumns = true;
            this.gridWafers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridWafers.EmptyText = "No wafers";
            this.gridWafers.ExportFileNamePrefix = "Wafers";
            this.gridWafers.ExportSheetName = "Wafers";
            this.gridWafers.Location = new System.Drawing.Point(8, 40);
            this.gridWafers.Name = "gridWafers";
            this.gridWafers.Size = new System.Drawing.Size(324, 192);
            this.gridWafers.TabIndex = 0;
            this.gridWafers.SelectionChanged += new System.EventHandler(this.OnWaferSelectionChanged);
            this.gridWafers.Child = null;
            //
            // LotHistoryForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(247)))), ((int)(((byte)(248)))), ((int)(((byte)(250)))));
            this.ClientSize = new System.Drawing.Size(1540, 800);
            this.Controls.Add(this.mainZone);
            this.Controls.Add(this.spSearch);
            this.Controls.Add(this.searchCard);
            this.Controls.Add(this.spTitle);
            this.Controls.Add(this.titlePanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimumSize = new System.Drawing.Size(1240, 660);
            this.Name = "LotHistoryForm";
            this.Padding = new System.Windows.Forms.Padding(12);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Lot History";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.titlePanel.ResumeLayout(false);
            this.searchCard.ResumeLayout(false);
            this.mainZone.ResumeLayout(false);
            this.rightZone.ResumeLayout(false);
            this.tabHistory.ResumeLayout(false);
            this.pageLotHistory.ResumeLayout(false);
            this.pageWaferHistory.ResumeLayout(false);
            this.detailCard.ResumeLayout(false);
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.leftZone.ResumeLayout(false);
            this.treeCard.ResumeLayout(false);
            this.waferCard.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel titlePanel;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblTitle;
        private Modern.Lab.WinForms.Controls.Display.ModernStatusBadge badgeEnv;
        private System.Windows.Forms.Panel spTitle;
        private Modern.Lab.WinForms.Controls.Layout.ModernCardPanel searchCard;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblLotId;
        private Modern.Lab.WinForms.Controls.Input.ModernTextBox txtLotId;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnRefresh;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnReset;
        private System.Windows.Forms.Panel spSearch;
        private System.Windows.Forms.Panel mainZone;
        private System.Windows.Forms.Panel leftZone;
        private Modern.Lab.WinForms.Controls.Layout.ModernGroupBox treeCard;
        private Modern.Lab.WinForms.Controls.Data.ModernTreeList treeLotTree;
        private System.Windows.Forms.Splitter spWafer;
        private Modern.Lab.WinForms.Controls.Layout.ModernGroupBox waferCard;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridWafers;
        private Modern.Lab.WinForms.Controls.Layout.ModernSplitContainer splitMain;
        private System.Windows.Forms.Panel rightZone;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridLotHistory;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridWaferHistory;
        private Modern.Lab.WinForms.Controls.Layout.ModernTabControl tabHistory;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnExcel;
        private Modern.Lab.WinForms.Controls.Layout.ModernTabPage pageLotHistory;
        private Modern.Lab.WinForms.Controls.Layout.ModernTabPage pageWaferHistory;
        private System.Windows.Forms.Panel spDetail;
        private Modern.Lab.WinForms.Controls.Layout.ModernGroupBox detailCard;
        private Modern.Lab.WinForms.Controls.Display.ModernFieldList fieldDetail;
    }
}
