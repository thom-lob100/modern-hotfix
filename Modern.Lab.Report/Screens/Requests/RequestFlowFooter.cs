using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Display;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Display;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowFooter : Panel
    {
        internal const int PanelHeight = 92;
        private const int StepsHeight = 58;
        private const int MarkHeight = 22;
        private const int MarkGap = 14;
        private const string LabelColumn = "LABEL";
        private const string StateColumn = "STATE";
        private const string Separator = " · ";

        private readonly ModernStepIndicator steps = new ModernStepIndicator();
        private readonly Label updated = new Label();

        internal RequestFlowFooter()
        {
            this.steps.Dock = DockStyle.Top;
            this.steps.Height = this.Px(StepsHeight);
            this.steps.DisplayMember = LabelColumn;
            this.steps.StateMember = StateColumn;
            this.Controls.Add(this.BuildLegend());
            this.Controls.Add(this.steps);
            this.Clear();
        }

        internal void Show(RequestFlowKpi kpi, DateTime asOf)
        {
            this.steps.DataSource = StepTable(kpi);
            this.updated.Text = "Updated " + RequestFlowRows.TimeText(asOf);
        }

        internal void Clear()
        {
            this.steps.DataSource = StepTable(null);
            this.updated.Text = string.Empty;
        }

        private static DataTable StepTable(RequestFlowKpi kpi)
        {
            DataTable table = new DataTable("RequestFlowSteps");
            table.Locale = CultureInfo.InvariantCulture;
            table.Columns.Add(LabelColumn, typeof(string));
            table.Columns.Add(StateColumn, typeof(string));

            for (int step = 0; step < RequestFlowKpi.Captions.Length; step++)
            {
                string caption = RequestFlowKpi.Captions[step];

                if (kpi == null)
                {
                    table.Rows.Add(caption, ModernStepState.Pending.ToString());
                    continue;
                }

                int failed = kpi.Failed(step);
                string label = caption + " " + Number(kpi.Reached(step)) + (failed > 0 ? Separator + Number(failed) + " fail" : string.Empty);
                ModernStepState state = failed > 0 ? ModernStepState.Failed
                        : kpi.Here(step) ? ModernStepState.Current
                        : kpi.Reached(step) > 0 ? ModernStepState.Completed
                        : ModernStepState.Pending;
                table.Rows.Add(label, state.ToString());
            }

            return table;
        }

        private Control BuildLegend()
        {
            Panel legend = new Panel();
            legend.Dock = DockStyle.Fill;

            FlowLayoutPanel marks = new FlowLayoutPanel();
            marks.Dock = DockStyle.Fill;
            marks.WrapContents = false;
            marks.Margin = Padding.Empty;
            marks.Padding = new Padding(this.Px(6), this.Px(6), 0, 0);
            marks.Controls.Add(this.LegendText(RequestFlowRows.PassedMark + " 11-30 14:20  done"));
            this.AddMark(marks, RequestFlowRows.FailedMark + " 12-01 09:05", RequestFlowRows.FailColor, "fail");
            this.AddMark(marks, RequestFlowRows.RunningMark + " 1d 4h", RequestFlowRows.HereColor, "running");
            this.AddMark(marks, RequestFlowRows.WaitingMark + " 1d 4h", RequestFlowRows.HereColor, "waiting  (time at the step)");
            this.AddMark(marks, RequestFlowRows.WaitingMark + " 3d 2h", RequestFlowRows.OverColor, "over 3 days at one step");
            this.AddMark(marks, RequestFlowRows.NoResultText, RequestFlowRows.NoResultColor, "ended without a result");

            this.updated.AutoSize = false;
            this.updated.Dock = DockStyle.Right;
            this.updated.Width = this.Px(160);
            this.updated.Padding = new Padding(0, this.Px(6), this.Px(6), this.Px(6));
            this.updated.TextAlign = ContentAlignment.MiddleRight;
            this.updated.Font = ModernFonts.Body;
            this.updated.ForeColor = ModernTheme.TextSecondary;

            legend.Controls.Add(marks);
            legend.Controls.Add(this.updated);
            return legend;
        }

        private void AddMark(FlowLayoutPanel marks, string sample, string color, string meaning)
        {
            ModernStatusBadge badge = new ModernStatusBadge();
            badge.Shape = BadgeShape.Pill;
            badge.AutoSize = true;
            badge.Color = color;
            badge.Text = sample;
            badge.Height = this.Px(MarkHeight);
            badge.Margin = new Padding(this.Px(MarkGap), 0, this.Px(4), 0);
            marks.Controls.Add(badge);
            marks.Controls.Add(this.LegendText(meaning));
        }

        private Label LegendText(string text)
        {
            Label label = new Label();
            label.AutoSize = false;
            label.Text = text;
            label.Font = ModernFonts.Body;
            label.ForeColor = ModernTheme.TextSecondary;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Size = new Size(TextRenderer.MeasureText(text, ModernFonts.Body).Width + this.Px(4), this.Px(MarkHeight));
            label.Margin = Padding.Empty;
            return label;
        }

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
