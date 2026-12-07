namespace Modern.Lab.Report
{
    public partial class RequestReportDetailDialogForm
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
            this.fieldRequest = new Modern.Lab.WinForms.Controls.Display.ModernFieldList();
            this.gridSteps = new Modern.Lab.WinForms.Controls.Data.ModernDataGrid();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.btnClose = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // fieldRequest
            //
            this.fieldRequest.Columns = 4;
            this.fieldRequest.Dock = System.Windows.Forms.DockStyle.Top;
            this.fieldRequest.Location = new System.Drawing.Point(16, 16);
            this.fieldRequest.Name = "fieldRequest";
            this.fieldRequest.Size = new System.Drawing.Size(1368, 92);
            this.fieldRequest.TabIndex = 0;
            //
            // gridSteps
            //
            this.gridSteps.AllowColumnFilters = false;
            this.gridSteps.AutoFitColumns = true;
            this.gridSteps.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridSteps.EmptyText = "No process data";
            this.gridSteps.Location = new System.Drawing.Point(16, 108);
            this.gridSteps.Name = "gridSteps";
            this.gridSteps.ShowStatusBar = false;
            this.gridSteps.Size = new System.Drawing.Size(1368, 548);
            this.gridSteps.TabIndex = 1;
            this.gridSteps.Child = null;
            //
            // buttonPanel
            //
            this.buttonPanel.Controls.Add(this.btnClose);
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(16, 656);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(1368, 48);
            this.buttonPanel.TabIndex = 2;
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
            // RequestReportDetailDialogForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AcceptButton = this.btnClose;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(1400, 720);
            this.Controls.Add(this.gridSteps);
            this.Controls.Add(this.fieldRequest);
            this.Controls.Add(this.buttonPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.Name = "RequestReportDetailDialogForm";
            this.Padding = new System.Windows.Forms.Padding(16);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Request Report Detail";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private Modern.Lab.WinForms.Controls.Display.ModernFieldList fieldRequest;
        private Modern.Lab.WinForms.Controls.Data.ModernDataGrid gridSteps;
        private System.Windows.Forms.Panel buttonPanel;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnClose;
    }
}
