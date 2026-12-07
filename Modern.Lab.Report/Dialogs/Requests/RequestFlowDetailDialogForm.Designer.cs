namespace Modern.Lab.Report
{
    public partial class RequestFlowDetailDialogForm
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
            this.lblRequest = new System.Windows.Forms.Label();
            this.lblLogistics = new System.Windows.Forms.Label();
            this.gridLines = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.btnClose = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // lblRequest
            //
            this.lblRequest.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblRequest.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblRequest.Location = new System.Drawing.Point(16, 16);
            this.lblRequest.Name = "lblRequest";
            this.lblRequest.Size = new System.Drawing.Size(1368, 32);
            this.lblRequest.TabIndex = 0;
            this.lblRequest.Text = "Request";
            this.lblRequest.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblLogistics
            //
            this.lblLogistics.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblLogistics.Location = new System.Drawing.Point(16, 48);
            this.lblLogistics.Name = "lblLogistics";
            this.lblLogistics.Size = new System.Drawing.Size(1368, 32);
            this.lblLogistics.TabIndex = 1;
            this.lblLogistics.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // gridLines
            //
            this.gridLines.AllowColumnFilters = false;
            this.gridLines.AutoFitColumns = true;
            this.gridLines.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridLines.EmptyText = "No rows";
            this.gridLines.Location = new System.Drawing.Point(16, 80);
            this.gridLines.Name = "gridLines";
            this.gridLines.ShowStatusBar = true;
            this.gridLines.Size = new System.Drawing.Size(1368, 416);
            this.gridLines.TabIndex = 2;
            this.gridLines.Child = null;
            //
            // buttonPanel
            //
            this.buttonPanel.Controls.Add(this.btnClose);
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(16, 496);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(1368, 48);
            this.buttonPanel.TabIndex = 3;
            //
            // btnClose
            //
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Subtle;
            this.btnClose.Location = new System.Drawing.Point(1280, 12);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(88, 32);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.OnCloseClick);
            this.btnClose.Child = null;
            //
            // RequestFlowDetailDialogForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AcceptButton = this.btnClose;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1400, 560);
            this.Controls.Add(this.gridLines);
            this.Controls.Add(this.lblLogistics);
            this.Controls.Add(this.lblRequest);
            this.Controls.Add(this.buttonPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.Name = "RequestFlowDetailDialogForm";
            this.Padding = new System.Windows.Forms.Padding(16);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Request Flow Detail";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label lblRequest;
        private System.Windows.Forms.Label lblLogistics;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridLines;
        private System.Windows.Forms.Panel buttonPanel;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnClose;
    }
}
