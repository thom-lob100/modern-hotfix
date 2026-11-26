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
            this.radialMenu = new Modern.Lab.WinForms.Controls.Selection.ModernRadialMenu();
            this.SuspendLayout();
            //
            // radialMenu
            //
            this.radialMenu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.radialMenu.EmptyText = "No menus";
            this.radialMenu.Name = "radialMenu";
            this.radialMenu.TabIndex = 0;
            //
            // ModernMenuPanelForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(640, 640);
            this.Controls.Add(this.radialMenu);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ModernMenuPanelForm";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Menu";
            this.ResumeLayout(false);
        }

        #endregion

        private Modern.Lab.WinForms.Controls.Selection.ModernRadialMenu radialMenu;
    }
}
