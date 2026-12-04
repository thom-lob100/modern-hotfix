using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowFooter : Panel
    {
        internal const int PanelHeight = 137;
        private const int TrailTop = 1;
        private const int TrailHeight = 68;
        private const int TrailPadX = 18;
        private const int CaptionWidth = 128;
        private const int DotTop = 15;
        private const int DotSize = 22;
        private const int DotBorder = 2;
        private const int DotBaseline = 30;
        private const int ConnectorTop = 26;
        private const int ConnectorHeight = 2;
        private const int LabelBaseline = 54;
        private const int LegendLine = 69;
        private const int LegendHeight = 36;
        private const int LegendPadX = 16;
        private const int LegendGap = 18;
        private const int PillTop = 78;
        private const int PillHeight = 20;
        private const int PillPadX = 10;
        private const int LegendBaseline = 93;
        private const int SwatchTop = 82;
        private const int SwatchWidth = 14;
        private const int SwatchHeight = 12;
        private const int SwatchRadius = 3;
        private const int SwatchGap = 5;
        private const int StatusLine = 106;
        private const int StatusBaseline = 127;
        private const string Separator = " · ";

        private static readonly int[] CaptionBaselines = { 25, 40, 56 };
        private static readonly string[] CaptionLines = { "By provided time", "requests · wafers · chips", "· lamellas" };

        private static readonly string[] SwatchKeys =
        {
            "Brush.Tone.SquareScrap", "Brush.Tone.SquareDone", "Brush.Tone.SquareFail", "Brush.Tone.SquareRun",
            "Brush.Tone.SquareWait", "Brush.Tone.SquareOver", "Brush.Tone.SquarePlan"
        };

        private static readonly string[] SwatchNames = { "scrap ", "done ", "fail ", "running ", "waiting ", "over 3d ", "not started" };

        private readonly Step[] steps = new Step[RequestFlowKpi.Captions.Length];
        private string status = string.Empty;

        internal RequestFlowFooter()
        {
            this.DoubleBuffered = true;
            this.Clear();
        }

        internal void Show(RequestFlowKpi kpi, int rows, int lots)
        {
            for (int step = 0; step < this.steps.Length; step++)
            {
                int failed = kpi.Failed(step);
                StepState state = failed > 0 ? StepState.Failed
                        : kpi.Here(step) ? StepState.Current
                        : kpi.Reached(step) > 0 ? StepState.Done
                        : StepState.Pending;
                this.steps[step] = new Step(
                        RequestFlowKpi.Captions[step], Number(kpi.Reached(step)), failed > 0 ? Number(failed) + " fail" : string.Empty, state);
            }

            this.status = Number(rows) + " rows" + Separator + "Requests " + Number(kpi.Requests) + Separator + "Lots " + Number(lots);
            this.Invalidate();
        }

        internal void Clear()
        {
            for (int step = 0; step < this.steps.Length; step++)
            {
                this.steps[step] = new Step(RequestFlowKpi.Captions[step], string.Empty, string.Empty, StepState.Pending);
            }

            this.status = string.Empty;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            int width = this.ClientSize.Width;
            this.DrawTrail(graphics, width);
            this.DrawLegend(graphics, width);
            this.DrawStatus(graphics, width);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            this.Invalidate();
        }

        private void DrawTrail(Graphics graphics, int width)
        {
            FillRect(graphics, RequestFlowPaint.Token("Brush.Trail.Line"), 0, 0, width, this.Px(TrailTop));
            FillRect(graphics, RequestFlowPaint.Token("Brush.Trail.Background"), 0, this.Px(TrailTop), width, this.Px(TrailHeight));

            for (int line = 0; line < CaptionLines.Length; line++)
            {
                RequestFlowPaint.Left(
                        graphics, CaptionLines[line], RequestFlowPaint.Text12, RequestFlowPaint.Token("Brush.Trail.Caption"),
                        this.Px(TrailPadX), this.Px(CaptionBaselines[line]));
            }

            double start = this.Px(TrailPadX + CaptionWidth);
            double span = Math.Max(0d, width - this.Px(TrailPadX) - start) / this.steps.Length;
            int[] centers = new int[this.steps.Length];

            for (int index = 0; index < centers.Length; index++)
            {
                centers[index] = (int)Math.Round(start + ((index + 0.5d) * span) - (this.Px(DotSize) / 2d), MidpointRounding.AwayFromZero) + (this.Px(DotSize) / 2);
            }

            for (int index = 1; index < centers.Length; index++)
            {
                FillRect(
                        graphics, RequestFlowPaint.Token("Brush.Trail.Connector"),
                        centers[index - 1], this.Px(ConnectorTop), centers[index] - centers[index - 1], this.Px(ConnectorHeight));
            }

            for (int index = 0; index < centers.Length; index++)
            {
                this.DrawDot(graphics, this.steps[index], index + 1, centers[index]);
                this.DrawLabel(graphics, this.steps[index], centers[index], (int)Math.Floor(span));
            }
        }

        private void DrawDot(Graphics graphics, Step step, int number, int center)
        {
            int size = this.Px(DotSize);
            int border = this.Px(DotBorder);
            int left = center - (size / 2);
            int top = this.Px(DotTop);
            string edge = step.State == StepState.Failed ? "Brush.Trail.Fail"
                    : step.State == StepState.Current ? "Brush.Trail.Current"
                    : step.State == StepState.Done ? "Brush.Trail.DoneBorder"
                    : "Brush.Trail.PendingBorder";
            string fill = step.State == StepState.Failed ? "Brush.Trail.Fail"
                    : step.State == StepState.Current ? "Brush.Trail.Current"
                    : step.State == StepState.Done ? "Brush.Trail.DoneFill"
                    : "Brush.Trail.PendingFill";
            string ink = step.State == StepState.Done ? "Brush.Trail.DoneText"
                    : step.State == StepState.Pending ? "Brush.Trail.PendingText"
                    : "Brush.Trail.OnDot";

            using (SolidBrush outer = new SolidBrush(RequestFlowPaint.Token(edge)))
            using (SolidBrush inner = new SolidBrush(RequestFlowPaint.Token(fill)))
            {
                graphics.FillEllipse(outer, left, top, size, size);
                graphics.FillEllipse(inner, left + border, top + border, size - (border * 2), size - (border * 2));
            }

            string text = number.ToString(CultureInfo.InvariantCulture);
            float textWidth = RequestFlowPaint.Width(graphics, text, RequestFlowPaint.Text11);
            RequestFlowPaint.Left(graphics, text, RequestFlowPaint.Text11, RequestFlowPaint.Token(ink), center - (textWidth / 2f), this.Px(DotBaseline));
        }

        private void DrawLabel(Graphics graphics, Step step, int center, int room)
        {
            Color color = RequestFlowPaint.Token("Brush.Trail.Label");
            string head = step.Count.Length > 0 ? step.Caption + " " : step.Caption;
            string tail = step.Fail.Length > 0 ? Separator : string.Empty;
            float total = RequestFlowPaint.Width(graphics, head, RequestFlowPaint.Text125)
                    + RequestFlowPaint.Width(graphics, step.Count, RequestFlowPaint.Heavy125)
                    + RequestFlowPaint.Width(graphics, tail, RequestFlowPaint.Text125)
                    + RequestFlowPaint.Width(graphics, step.Fail, RequestFlowPaint.Strong125);
            int baseline = this.Px(LabelBaseline);

            if (total > room - this.Px(4))
            {
                RequestFlowPaint.Clipped(
                        graphics, head + step.Count + tail + step.Fail, RequestFlowPaint.Text125, color,
                        center - (room / 2) + this.Px(2), baseline, Math.Max(0, room - this.Px(4)));
                return;
            }

            float x = center - (total / 2f);
            x = RequestFlowPaint.Left(graphics, head, RequestFlowPaint.Text125, color, x, baseline);
            x = RequestFlowPaint.Left(graphics, step.Count, RequestFlowPaint.Heavy125, color, x, baseline);
            x = RequestFlowPaint.Left(graphics, tail, RequestFlowPaint.Text125, color, x, baseline);
            RequestFlowPaint.Left(graphics, step.Fail, RequestFlowPaint.Strong125, RequestFlowPaint.Token("Brush.Tone.Red"), x, baseline);
        }

        private void DrawLegend(Graphics graphics, int width)
        {
            FillRect(graphics, RequestFlowPaint.Token("Brush.Trail.LegendLine"), 0, this.Px(LegendLine), width, 1);
            FillRect(graphics, ModernTheme.Surface, 0, this.Px(LegendLine) + 1, width, this.Px(LegendHeight));

            Color color = RequestFlowPaint.Token("Brush.Trail.LegendText");
            Font font = RequestFlowPaint.Text125;
            int baseline = this.Px(LegendBaseline);
            int right = width - this.Px(LegendPadX);
            float swatches = RequestFlowPaint.Width(graphics, "lot bar: ", font);

            foreach (string name in SwatchNames)
            {
                swatches += this.Px(SwatchWidth + SwatchGap) + RequestFlowPaint.Width(graphics, name, font);
            }

            float cursor = right - swatches;
            int limit = (int)Math.Floor(cursor) - this.Px(LegendGap);
            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(0, this.Px(LegendLine) + 1, Math.Max(0, limit), this.Px(LegendHeight)));
            float x = this.Px(LegendPadX);
            x = RequestFlowPaint.Left(graphics, RequestFlowRows.PassedMark + " 11-30 14:20 = done", font, color, x, baseline) + this.Px(LegendGap);
            x = this.DrawSample(graphics, RequestFlowRows.FailedMark + " time", "Fail", " fail", x, baseline) + this.Px(LegendGap);
            x = this.DrawSample(
                    graphics, RequestFlowRows.RunningMark + " / " + RequestFlowRows.WaitingMark + " 1d 4h", "Run",
                    " running / waiting · time at step", x, baseline) + this.Px(LegendGap);
            this.DrawSample(graphics, RequestFlowRows.WaitingMark + " 3d 2h", "Over", " over 3 days", x, baseline);
            graphics.Restore(state);

            cursor = RequestFlowPaint.Left(graphics, "lot bar: ", font, color, cursor, baseline);

            for (int index = 0; index < SwatchNames.Length; index++)
            {
                RectangleF box = new RectangleF(cursor, this.Px(SwatchTop), this.Px(SwatchWidth), this.Px(SwatchHeight));

                if (index == SwatchNames.Length - 1)
                {
                    RequestFlowPaint.Fill(graphics, RequestFlowPaint.Token("Brush.Tone.SquarePlanBorder"), box, this.Px(SwatchRadius));
                    RequestFlowPaint.Fill(
                            graphics, RequestFlowPaint.Token(SwatchKeys[index]),
                            new RectangleF(box.Left + 1.5f, box.Top + 1.5f, box.Width - 3f, box.Height - 3f), this.Px(SwatchRadius) - 1.5f);
                }
                else
                {
                    RequestFlowPaint.Fill(graphics, RequestFlowPaint.Token(SwatchKeys[index]), box, this.Px(SwatchRadius));
                }

                cursor += this.Px(SwatchWidth + SwatchGap);
                cursor = RequestFlowPaint.Left(graphics, SwatchNames[index], font, color, cursor, baseline);
            }
        }

        private float DrawSample(Graphics graphics, string sample, string tone, string meaning, float left, int baseline)
        {
            float x = RequestFlowPaint.Pill(
                    graphics, sample, "Brush.Tone." + tone + "Background", "Brush.Tone." + tone + "Text",
                    left, this.Px(PillTop), this.Px(PillHeight), this.Px(PillPadX), baseline);
            return RequestFlowPaint.Left(graphics, meaning, RequestFlowPaint.Text125, RequestFlowPaint.Token("Brush.Trail.LegendText"), x, baseline);
        }

        private void DrawStatus(Graphics graphics, int width)
        {
            FillRect(graphics, RequestFlowPaint.Token("Brush.Trail.LegendLine"), 0, this.Px(StatusLine), width, 1);
            FillRect(graphics, ModernTheme.Surface, 0, this.Px(StatusLine) + 1, width, Math.Max(0, this.ClientSize.Height - this.Px(StatusLine) - 1));
            RequestFlowPaint.Clipped(
                    graphics, this.status, RequestFlowPaint.Text125, RequestFlowPaint.Token("Brush.Trail.StatusText"),
                    this.Px(LegendPadX), this.Px(StatusBaseline), Math.Max(0, width - (this.Px(LegendPadX) * 2)));
        }

        private static void FillRect(Graphics graphics, Color color, int left, int top, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            SmoothingMode mode = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.None;

            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillRectangle(brush, left, top, width, height);
            }

            graphics.SmoothingMode = mode;
        }

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private enum StepState
        {
            Pending,
            Done,
            Current,
            Failed
        }

        private sealed class Step
        {
            internal Step(string caption, string count, string fail, StepState state)
            {
                this.Caption = caption;
                this.Count = count;
                this.Fail = fail;
                this.State = state;
            }

            internal string Caption { get; private set; }

            internal string Count { get; private set; }

            internal string Fail { get; private set; }

            internal StepState State { get; private set; }
        }
    }
}
