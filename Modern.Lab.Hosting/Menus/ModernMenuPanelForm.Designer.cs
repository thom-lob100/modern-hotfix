namespace Modern.Lab.Hosting.Menus
{
    public partial class ModernMenuPanelForm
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
            this.treeMenu = new Modern.Lab.WinForms.Controls.Selection.ModernTreeView();
            this.lblTitle = new Modern.Lab.WinForms.Controls.Display.ModernLabel();
            this.SuspendLayout();
            //
            // treeMenu
            //
            this.treeMenu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeMenu.EmptyText = "No menus";
            this.treeMenu.Name = "treeMenu";
            this.treeMenu.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTitle.Height = 36;
            this.lblTitle.Kind = Modern.Lab.Controls.Wpf.Display.LabelKind.Title;
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Text = "Menu";
            //
            // ModernMenuPanelForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(300, 640);
            this.Controls.Add(this.treeMenu);
            this.Controls.Add(this.lblTitle);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ModernMenuPanelForm";
            this.Padding = new System.Windows.Forms.Padding(12, 8, 13, 12);
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Menu";
            this.ResumeLayout(false);
        }

        #endregion

        private Modern.Lab.WinForms.Controls.Selection.ModernTreeView treeMenu;
        private Modern.Lab.WinForms.Controls.Display.ModernLabel lblTitle;
    }
}
