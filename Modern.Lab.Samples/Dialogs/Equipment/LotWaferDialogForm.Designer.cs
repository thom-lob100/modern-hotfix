namespace Modern.Lab.Samples
{
    public partial class LotWaferDialogForm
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
            this.components = new System.ComponentModel.Container();
            this.card = new Modern.Lab.WinForms.Controls.Layout.ModernCardPanel();
            this.headerPanel = new System.Windows.Forms.TableLayoutPanel();
            this.lblLotId = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.badgeJob = new Modern.Lab.WinForms.Controls.Display.ModernStatusBadge();
            this.lblKind = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.lblCount = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.railWafers = new Modern.Lab.WinForms.Controls.Display.ModernWaferRail();
            this.lblNote = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.gapCard = new System.Windows.Forms.Panel();
            this.buttonPanel = new System.Windows.Forms.Panel();
            this.btnClose = new Modern.Lab.WinForms.Controls.Input.ModernButton();
            this.tipLotId = new Modern.Lab.WinForms.Controls.Display.ModernToolTip(this.components);
            this.card.SuspendLayout();
            this.headerPanel.SuspendLayout();
            this.buttonPanel.SuspendLayout();
            this.SuspendLayout();
            //
            // card
            //
            this.card.Controls.Add(this.railWafers);
            this.card.Controls.Add(this.headerPanel);
            this.card.Dock = System.Windows.Forms.DockStyle.Fill;
            this.card.Location = new System.Drawing.Point(16, 16);
            this.card.Name = "card";
            this.card.Padding = new System.Windows.Forms.Padding(12, 12, 12, 10);
            this.card.Size = new System.Drawing.Size(308, 520);
            this.card.TabIndex = 0;
            //
            // headerPanel
            //
            this.headerPanel.ColumnCount = 2;
            this.headerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.headerPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.headerPanel.Controls.Add(this.lblLotId, 0, 0);
            this.headerPanel.Controls.Add(this.badgeJob, 1, 0);
            this.headerPanel.Controls.Add(this.lblKind, 0, 1);
            this.headerPanel.Controls.Add(this.lblCount, 1, 1);
            this.headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.headerPanel.Location = new System.Drawing.Point(12, 12);
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.headerPanel.RowCount = 2;
            this.headerPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.headerPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.headerPanel.Size = new System.Drawing.Size(284, 62);
            this.headerPanel.TabIndex = 0;
            //
            // lblLotId
            //
            this.lblLotId.BackColor = System.Drawing.Color.Transparent;
            this.lblLotId.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblLotId.Kind = Modern.Lab.Controls.Wpf.Display.LabelKind.Title;
            this.lblLotId.Location = new System.Drawing.Point(3, 3);
            this.lblLotId.Name = "lblLotId";
            this.lblLotId.Size = new System.Drawing.Size(158, 24);
            this.lblLotId.TabIndex = 0;
            this.lblLotId.Text = "Lot";
            //
            // badgeJob
            //
            this.badgeJob.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.badgeJob.Location = new System.Drawing.Point(184, 4);
            this.badgeJob.Name = "badgeJob";
            this.badgeJob.Size = new System.Drawing.Size(96, 22);
            this.badgeJob.TabIndex = 1;
            this.badgeJob.Text = "";
            //
            // lblKind
            //
            this.lblKind.BackColor = System.Drawing.Color.Transparent;
            this.lblKind.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblKind.Location = new System.Drawing.Point(3, 33);
            this.lblKind.Name = "lblKind";
            this.lblKind.Size = new System.Drawing.Size(158, 18);
            this.lblKind.TabIndex = 2;
            this.lblKind.Text = "";
            //
            // lblCount
            //
            this.lblCount.BackColor = System.Drawing.Color.Transparent;
            this.lblCount.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblCount.Location = new System.Drawing.Point(167, 33);
            this.lblCount.Name = "lblCount";
            this.lblCount.Size = new System.Drawing.Size(114, 18);
            this.lblCount.TabIndex = 3;
            this.lblCount.Text = "";
            this.lblCount.TextAlignment = System.Windows.Forms.HorizontalAlignment.Right;
            //
            // railWafers
            //
            this.railWafers.Dock = System.Windows.Forms.DockStyle.Fill;
            this.railWafers.EmptyText = "Loading the list…";
            this.railWafers.Location = new System.Drawing.Point(12, 74);
            this.railWafers.Name = "railWafers";
            this.railWafers.Size = new System.Drawing.Size(284, 436);
            this.railWafers.TabIndex = 1;
            this.railWafers.Child = null;
            //
            // lblNote
            //
            this.lblNote.BackColor = System.Drawing.Color.Transparent;
            this.lblNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblNote.Location = new System.Drawing.Point(16, 512);
            this.lblNote.Name = "lblNote";
            this.lblNote.Size = new System.Drawing.Size(308, 24);
            this.lblNote.TabIndex = 2;
            this.lblNote.Text = "";
            this.lblNote.Visible = false;
            //
            // gapCard
            //
            this.gapCard.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.gapCard.Location = new System.Drawing.Point(16, 536);
            this.gapCard.Name = "gapCard";
            this.gapCard.Size = new System.Drawing.Size(308, 6);
            //
            // buttonPanel
            //
            this.buttonPanel.Controls.Add(this.btnClose);
            this.buttonPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.buttonPanel.Location = new System.Drawing.Point(16, 542);
            this.buttonPanel.Name = "buttonPanel";
            this.buttonPanel.Size = new System.Drawing.Size(308, 48);
            this.buttonPanel.TabIndex = 3;
            //
            // btnClose
            //
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClose.Kind = Modern.Lab.Controls.Wpf.Input.ButtonKind.Subtle;
            this.btnClose.Location = new System.Drawing.Point(220, 12);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(88, 32);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.OnCloseClick);
            this.btnClose.Child = null;
            //
            // LotWaferDialogForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(340, 606);
            this.Controls.Add(this.card);
            this.Controls.Add(this.lblNote);
            this.Controls.Add(this.gapCard);
            this.Controls.Add(this.buttonPanel);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "LotWaferDialogForm";
            this.Padding = new System.Windows.Forms.Padding(16);
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Lot";
            this.Load += new System.EventHandler(this.OnFormLoad);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.OnFormClosed);
            this.card.ResumeLayout(false);
            this.headerPanel.ResumeLayout(false);
            this.buttonPanel.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Modern.Lab.WinForms.Controls.Layout.ModernCardPanel card;
        private System.Windows.Forms.TableLayoutPanel headerPanel;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblLotId;
        private Modern.Lab.WinForms.Controls.Display.ModernStatusBadge badgeJob;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblKind;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblCount;
        private Modern.Lab.WinForms.Controls.Display.ModernWaferRail railWafers;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblNote;
        private System.Windows.Forms.Panel gapCard;
        private System.Windows.Forms.Panel buttonPanel;
        private Modern.Lab.WinForms.Controls.Input.ModernButton btnClose;
        private Modern.Lab.WinForms.Controls.Display.ModernToolTip tipLotId;
    }
}
