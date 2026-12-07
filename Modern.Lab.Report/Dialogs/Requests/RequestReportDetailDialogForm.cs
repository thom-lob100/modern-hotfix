using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Captions;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Schema;

namespace Modern.Lab.Report
{
    public partial class RequestReportDetailDialogForm : ModernFormBase
    {
        private const string GroupColumn = "DETAIL_GROUP";
        private const string ItemColumn = "DETAIL_ITEM";
        private const string ValueColumn = "DETAIL_VALUE";

        private ModernDataGridColumn[] columns = new ModernDataGridColumn[0];
        private DataRow row;
        private string screen = string.Empty;

        public RequestReportDetailDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.gridValues.AllowSorting = false;
            this.gridValues.Look = GridLook.List;
        }

        internal static void ShowFor(IWin32Window owner, ModernDataGridColumn[] columns, DataRow row)
        {
            if (columns == null || row == null)
            {
                return;
            }

            using (RequestReportDetailDialogForm dialog = new RequestReportDetailDialogForm())
            {
                dialog.columns = columns;
                dialog.row = row;
                dialog.screen = ModernLanguageApplier.ScreenOf(owner as Control);
                dialog.ShowDialog(owner);
            }
        }

        protected override void DeclareColumns()
        {
            ModernDataGridColumn value = new ModernDataGridColumn(ValueColumn, "Value", 220d);
            value.FillWidth = true;
            this.gridValues.ConfigureColumns(
                    new ModernDataGridColumn(GroupColumn, "Group", 110d),
                    new ModernDataGridColumn(ItemColumn, "Item", 170d),
                    value);
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode || this.row == null)
            {
                return;
            }

            RequestReportEntity entity = Schemas.RequestReport;
            DataTable values = new DataTable("RequestReportDetail");
            values.Locale = CultureInfo.InvariantCulture;
            values.Columns.Add(GroupColumn, typeof(string));
            values.Columns.Add(ItemColumn, typeof(string));
            values.Columns.Add(ValueColumn, typeof(string));
            string group = string.Empty;

            foreach (ModernDataGridColumn column in this.columns)
            {
                if (column.Kind == GridColumnKind.Rail || !this.row.Table.Columns.Contains(column.DataPropertyName))
                {
                    continue;
                }

                ModernDataGridColumn shown = new ModernDataGridColumn();
                shown.TopLabel = this.Translated(column.TopLabel, column);
                shown.HeaderText = this.Translated(column.HeaderText, column);
                shown.BottomLabel = this.Translated(column.BottomLabel, column);
                string caption = this.Translated(column.HeaderGroup, column);
                values.Rows.Add(
                        caption == group ? string.Empty : caption,
                        shown.PlainHeaderText,
                        TextOf(this.row[column.DataPropertyName], column.Format));
                group = caption;
            }

            values.AcceptChanges();
            this.lblRequest.Text = "Request " + entity.ReqSerialNo.Text(this.row) + "   ·   Sub " + entity.ReqSubSerialNo.Text(this.row);
            this.gridValues.DataSource = values;
        }

        private string Translated(string text, ModernDataGridColumn column)
        {
            return ModernLanguage.Translate(this.screen, text, column.DataPropertyName) ?? string.Empty;
        }

        private static string TextOf(object value, string format)
        {
            IFormattable typed = value as IFormattable;
            string text = Convert.ToString(value, CultureInfo.CurrentCulture).Trim();
            DateTime time;

            if (typed == null && DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out time))
            {
                typed = time;
            }

            return typed != null && !string.IsNullOrEmpty(format) ? typed.ToString(format, CultureInfo.InvariantCulture) : text;
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
