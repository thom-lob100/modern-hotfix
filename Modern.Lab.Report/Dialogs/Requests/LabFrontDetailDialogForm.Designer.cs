namespace Modern.Lab.Report
{
    public partial class LabFrontDetailDialogForm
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
            this.contentPanel = new System.Windows.Forms.Panel();
            this.headPanel = new System.Windows.Forms.Panel();
            this.requestStrip = new System.Windows.Forms.FlowLayoutPanel();
            this.lblSameLot = new System.Windows.Forms.Label();
            this.lblUpdated = new System.Windows.Forms.Label();
            this.summary = new Modern.Lab.Report.LabFrontDetailSummary();
            this.gridLines = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.linePanel = new Modern.Lab.Report.LabFrontDetailLine();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.btnClose = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.contentPanel.SuspendLayout();
            this.headPanel.SuspendLayout();
            this.requestStrip.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // contentPanel
            //
            this.contentPanel.Controls.Add(this.gridLines);
            this.contentPanel.Controls.Add(this.linePanel);
            this.contentPanel.Controls.Add(this.summary);
            this.contentPanel.Controls.Add(this.headPanel);
            this.contentPanel.Controls.Add(this.buttonPanel);
            this.contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentPanel.Location = new System.Drawing.Point(0, 0);
            this.contentPanel.Name = "contentPanel";
            this.contentPanel.Padding = new System.Windows.Forms.Padding(16);
            this.contentPanel.Size = new System.Drawing.Size(1700, 880);
            this.contentPanel.TabIndex = 0;
            //
            // headPanel
            //
            this.headPanel.Controls.Add(this.requestStrip);
            this.headPanel.Controls.Add(this.lblUpdated);
            this.headPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.headPanel.Location = new System.Drawing.Point(16, 16);
            this.headPanel.Name = "headPanel";
            this.headPanel.Size = new System.Drawing.Size(1668, 44);
            this.headPanel.TabIndex = 0;
            this.headPanel.Paint += new System.Windows.Forms.PaintEventHandler(this.OnHeadPaint);
            this.headPanel.Resize += new System.EventHandler(this.OnHeadResize);
            //
            // requestStrip
            //
            this.requestStrip.Controls.Add(this.lblSameLot);
            this.requestStrip.Location = new System.Drawing.Point(1440, 3);
            this.requestStrip.Name = "requestStrip";
            this.requestStrip.Size = new System.Drawing.Size(72, 41);
            this.requestStrip.TabIndex = 0;
            //
            // lblSameLot
            //
            this.lblSameLot.Location = new System.Drawing.Point(0, 0);
            this.lblSameLot.Margin = new System.Windows.Forms.Padding(0, 0, 8, 4);
            this.lblSameLot.Name = "lblSameLot";
            this.lblSameLot.Size = new System.Drawing.Size(64, 30);
            this.lblSameLot.TabIndex = 0;
            this.lblSameLot.Text = "Same lot";
            this.lblSameLot.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblUpdated
            //
            this.lblUpdated.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblUpdated.Location = new System.Drawing.Point(1528, 3);
            this.lblUpdated.Name = "lblUpdated";
            this.lblUpdated.Size = new System.Drawing.Size(140, 30);
            this.lblUpdated.TabIndex = 1;
            this.lblUpdated.Text = "Updated";
            this.lblUpdated.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // summary
            //
            this.summary.Dock = System.Windows.Forms.DockStyle.Top;
            this.summary.Location = new System.Drawing.Point(16, 60);
            this.summary.Name = "summary";
            this.summary.Size = new System.Drawing.Size(1668, 166);
            this.summary.TabIndex = 1;
            //
            // gridLines
            //
            this.gridLines.AllowColumnFilters = false;
            this.gridLines.AutoFitColumns = false;
            this.gridLines.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridLines.EmptyText = "No rows";
            this.gridLines.Location = new System.Drawing.Point(16, 226);
            this.gridLines.Name = "gridLines";
            this.gridLines.ShowStatusBar = true;
            this.gridLines.Size = new System.Drawing.Size(1136, 590);
            this.gridLines.TabIndex = 2;
            this.gridLines.SelectionChanged += new System.EventHandler(this.OnLineSelected);
            this.gridLines.Child = null;
            //
            // linePanel
            //
            this.linePanel.Dock = System.Windows.Forms.DockStyle.Right;
            this.linePanel.Location = new System.Drawing.Point(1152, 226);
            this.linePanel.Name = "linePanel";
            this.linePanel.Size = new System.Drawing.Size(532, 590);
            this.linePanel.TabIndex = 3;
            //
            // buttonPanel
            //
            this.buttonPanel.Controls.Add(this.btnClose);
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(16, 816);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(1668, 48);
            this.buttonPanel.TabIndex = 4;
            this.buttonPanel.Paint += new System.Windows.Forms.PaintEventHandler(this.OnLegendPaint);
            this.buttonPanel.Resize += new System.EventHandler(this.OnPaintedPanelResize);
            //
            // btnClose
            //
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Subtle;
            this.btnClose.Location = new System.Drawing.Point(1580, 12);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(88, 32);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.OnCloseClick);
            this.btnClose.Child = null;
            //
            // LabFrontDetailDialogForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AcceptButton = this.btnClose;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1700, 880);
            this.Controls.Add(this.contentPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(1060, 600);
            this.Name = "LabFrontDetailDialogForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Request Detail";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.contentPanel.ResumeLayout(false);
            this.headPanel.ResumeLayout(false);
            this.requestStrip.ResumeLayout(false);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel contentPanel;
        private System.Windows.Forms.Panel headPanel;
        private System.Windows.Forms.FlowLayoutPanel requestStrip;
        private System.Windows.Forms.Label lblSameLot;
        private System.Windows.Forms.Label lblUpdated;
        private Modern.Lab.Report.LabFrontDetailSummary summary;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridLines;
        private Modern.Lab.Report.LabFrontDetailLine linePanel;
        private System.Windows.Forms.Panel buttonPanel;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnClose;
    }
}
