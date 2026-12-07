namespace Modern.Lab.Report
{
    public partial class RequestFlowBranchDialogForm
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
            this.requestStrip = new System.Windows.Forms.FlowLayoutPanel();
            this.lotLabel = new System.Windows.Forms.Label();
            this.logisticsLabel = new System.Windows.Forms.Label();
            this.branchView = new Modern.Lab.Report.RequestFlowBranchView();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.btnClose = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.requestStrip.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // requestStrip
            //
            this.requestStrip.Controls.Add(this.lotLabel);
            this.requestStrip.Dock = System.Windows.Forms.DockStyle.Top;
            this.requestStrip.Location = new System.Drawing.Point(16, 16);
            this.requestStrip.MinimumSize = new System.Drawing.Size(0, 40);
            this.requestStrip.Name = "requestStrip";
            this.requestStrip.Size = new System.Drawing.Size(1208, 40);
            this.requestStrip.TabIndex = 0;
            this.requestStrip.Resize += new System.EventHandler(this.OnRequestStripResize);
            //
            // lotLabel
            //
            this.lotLabel.AutoSize = false;
            this.lotLabel.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lotLabel.Location = new System.Drawing.Point(0, 0);
            this.lotLabel.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.lotLabel.Name = "lotLabel";
            this.lotLabel.Size = new System.Drawing.Size(140, 30);
            this.lotLabel.TabIndex = 0;
            this.lotLabel.Text = "Lot";
            this.lotLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // logisticsLabel
            //
            this.logisticsLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this.logisticsLabel.Location = new System.Drawing.Point(16, 56);
            this.logisticsLabel.Name = "logisticsLabel";
            this.logisticsLabel.Size = new System.Drawing.Size(1208, 32);
            this.logisticsLabel.TabIndex = 1;
            this.logisticsLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // branchView
            //
            this.branchView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.branchView.Location = new System.Drawing.Point(16, 88);
            this.branchView.Name = "branchView";
            this.branchView.Size = new System.Drawing.Size(1208, 488);
            this.branchView.TabIndex = 2;
            //
            // buttonPanel
            //
            this.buttonPanel.Controls.Add(this.btnClose);
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(16, 576);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(1208, 48);
            this.buttonPanel.TabIndex = 3;
            //
            // btnClose
            //
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Subtle;
            this.btnClose.Location = new System.Drawing.Point(1120, 12);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(88, 32);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.OnCloseClick);
            this.btnClose.Child = null;
            //
            // RequestFlowBranchDialogForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AcceptButton = this.btnClose;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1240, 640);
            this.Controls.Add(this.branchView);
            this.Controls.Add(this.logisticsLabel);
            this.Controls.Add(this.requestStrip);
            this.Controls.Add(this.buttonPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.Name = "RequestFlowBranchDialogForm";
            this.Padding = new System.Windows.Forms.Padding(16);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Request";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.requestStrip.ResumeLayout(false);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.FlowLayoutPanel requestStrip;
        private System.Windows.Forms.Label lotLabel;
        private System.Windows.Forms.Label logisticsLabel;
        private Modern.Lab.Report.RequestFlowBranchView branchView;
        private System.Windows.Forms.Panel buttonPanel;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnClose;
    }
}
