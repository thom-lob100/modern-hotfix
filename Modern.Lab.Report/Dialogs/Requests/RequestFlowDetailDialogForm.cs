using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Hosting;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.WinForms.Controls.Data;

namespace Modern.Lab.Report
{
    public partial class RequestFlowDetailDialogForm : ModernFormBase
    {
        private List<DataRow> rows = new List<DataRow>();
        private DateTime asOf = DateTime.Now;
        private string serial = string.Empty;

        public RequestFlowDetailDialogForm()
        {
            this.InitializeComponent();
            this.InitializeModernForm(false);
            this.gridLines.AllowSorting = false;
            this.gridLines.Look = GridLook.List;
        }

        internal static void ShowFor(IWin32Window owner, DataTable data, string reqSerialNo, DateTime asOf)
        {
            string request = reqSerialNo ?? string.Empty;

            if (data == null || request.Trim().Length == 0)
            {
                return;
            }

            using (RequestFlowDetailDialogForm dialog = new RequestFlowDetailDialogForm())
            {
                dialog.rows = RequestFlowRows.LiveRows(data.Rows).FindAll(delegate (DataRow row)
                {
                    return string.Equals(RequestFlowRows.SerialKey(row), request, StringComparison.Ordinal);
                });
                dialog.asOf = asOf;
                dialog.serial = request;
                dialog.ShowDialog(owner);
            }
        }

        protected override void DeclareColumns()
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<ModernDataGridColumn> columns = new List<ModernDataGridColumn>(LabFrontDetailRows.ListDefinitions());
            ModernDataGridColumn recipe = new ModernDataGridColumn(entity.RecipeNm.Name, "Recipe");
            recipe.Kind = GridColumnKind.Tone;
            recipe.AllowFilter = false;
            recipe.LeftLine = true;
            columns.Insert(
                    1 + columns.FindIndex(delegate (ModernDataGridColumn column) { return column.DataPropertyName == entity.SampleNm.Name; }),
                    recipe);
            this.gridLines.ConfigureColumns(columns.ToArray());
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            if (IsDesignTime() || this.DesignMode || this.rows.Count == 0)
            {
                return;
            }

            RequestReportEntity entity = Schemas.RequestReport;
            RequestFlowRows.RequestFlow flow = RequestFlowRows.FlowOf(this.serial, this.rows, this.asOf);
            DataTable list = LabFrontDetailRows.BuildList(flow);
            list.Columns.Add(entity.RecipeNm.Name, typeof(string));

            for (int line = 0; line < flow.Rows.Count; line++)
            {
                list.Rows[line][entity.RecipeNm.Name] = entity.RecipeNm.Text(flow.Rows[line]);
            }

            list.AcceptChanges();
            string lotId = entity.LotId.Text(this.rows[0]);
            this.lblRequest.Text = "Request " + this.serial.Trim() + (lotId.Length > 0 ? "   ·   Lot " + lotId : string.Empty);
            this.lblLogistics.Text = Logistics(this.rows);
            this.gridLines.DataSource = list;
        }

        private static string Logistics(List<DataRow> rows)
        {
            Field[] dates = RequestFlowRows.Dates();
            List<string> parts = new List<string>();

            for (int index = 0; index < dates.Length; index++)
            {
                DateTime? time = RequestFlowRows.FirstTime(rows, dates[index]);
                parts.Add(RequestFlowKpi.Captions[index] + " " + (time.HasValue ? RequestFlowRows.TimeText(time) : RequestFlowRows.SkippedMark));
            }

            return string.Join("   ›   ", parts.ToArray());
        }

        private void OnCloseClick(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
