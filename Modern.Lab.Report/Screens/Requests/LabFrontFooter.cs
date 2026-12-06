using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class LabFrontFooter : Panel
    {
        internal const int PanelHeight = LineHeight + 1;
        private const int LineHeight = 30;
        private const int Baseline = 20;
        private const int PadX = 16;
        private const int ItemGap = 16;
        private const int PillHeight = 21;
        private const int PillPadX = 9;
        private const int ChipHeight = 18;
        private const int ChipPadX = 8;
        private const int ChipMarkGap = 5;
        private const int ChipMarkInset = 1;
        private const float ChipStroke = 1.5f;
        private const string ChipDigits = "00";
        private const string ChipSample = "1";
        private const string Separator = " · ";

        private static readonly Font ChipFont = ModernFonts.Create(12d, true, FontStyle.Regular);

        private string status = string.Empty;

        internal LabFrontFooter()
        {
            this.DoubleBuffered = true;
        }

        internal void Show(LabFrontRows.Totals totals)
        {
            this.status = Number(totals.Requests) + (totals.Requests == 1 ? " request" : " requests") + Separator
                    + Number(totals.Lots) + (totals.Lots == 1 ? " lot" : " lots") + Separator
                    + Number(totals.Lamellas) + (totals.Lamellas == 1 ? " lamella" : " lamellas");
            this.Arrange();
            this.Invalidate();
        }

        internal void Clear()
        {
            this.status = string.Empty;
            this.Arrange();
            this.Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.Arrange();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            int width = this.ClientSize.Width;
            FillRect(graphics, RequestFlowPaint.Token("Brush.Trail.LegendLine"), 0, 0, width, 1);
            FillRect(graphics, ModernTheme.Surface, 0, 1, width, Math.Max(0, this.ClientSize.Height - 1));

            int pad = this.Px(PadX);
            int baseline = 1 + this.Px(Baseline);
            float statusWidth = RequestFlowPaint.Width(graphics, this.status, RequestFlowPaint.Text125);
            float legendWidth = this.LegendWidth(graphics);
            bool single = this.Fits(width, statusWidth, legendWidth);

            RequestFlowPaint.Clipped(
                    graphics, this.status, RequestFlowPaint.Text125, RequestFlowPaint.Token("Brush.Trail.StatusText"),
                    pad, baseline, Math.Max(0, width - (pad * 2)));

            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(pad, 0, Math.Max(0, width - (pad * 2)), this.ClientSize.Height));
            this.DrawLegend(graphics, single ? width - pad - legendWidth : pad, single ? baseline : baseline + this.Px(LineHeight));
            graphics.Restore(state);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            this.Arrange();
            this.Invalidate();
        }

        private void Arrange()
        {
            if (!this.IsHandleCreated)
            {
                return;
            }

            bool single;

            using (Graphics graphics = this.CreateGraphics())
            {
                single = this.Fits(
                        this.ClientSize.Width, RequestFlowPaint.Width(graphics, this.status, RequestFlowPaint.Text125), this.LegendWidth(graphics));
            }

            int height = 1 + (this.Px(LineHeight) * (single ? 1 : 2));

            if (this.Height != height)
            {
                this.Height = height;
            }
        }

        private bool Fits(int width, float statusWidth, float legendWidth)
        {
            return statusWidth + this.Px(ItemGap) + legendWidth + (this.Px(PadX) * 2) <= width;
        }

        private float LegendWidth(Graphics graphics)
        {
            GraphicsState state = graphics.Save();
            graphics.SetClip(Rectangle.Empty);
            float width = this.DrawLegend(graphics, 0f, this.Px(Baseline));
            graphics.Restore(state);
            return width;
        }

        private float DrawLegend(Graphics graphics, float left, int baseline)
        {
            Color color = RequestFlowPaint.Token("Brush.Trail.LegendText");
            Font font = RequestFlowPaint.Text125;
            int gap = this.Px(ItemGap);
            string days = Number(RequestFlowRows.OverHours / 24);
            float x = left;
            x = RequestFlowPaint.Left(graphics, RequestFlowRows.PassedMark + " done", font, color, x, baseline) + gap;
            x = this.Sample(graphics, RequestFlowRows.RunningMark + " running", "Run", x, baseline) + gap;
            x = this.Sample(graphics, RequestFlowRows.WaitingMark + " waiting", "Run", x, baseline) + gap;
            x = this.Sample(graphics, RequestFlowRows.WaitingMark + " over " + days + " days", "Over", x, baseline) + gap;
            x = this.Chip(graphics, x, baseline);
            x = RequestFlowPaint.Left(graphics, " failed at that step", font, color, x, baseline) + gap;
            x = RequestFlowPaint.Left(graphics, "Scrap n/N = scrapped rows / all rows", font, color, x, baseline);
            return x - left;
        }

        private float Sample(Graphics graphics, string sample, string tone, float left, int baseline)
        {
            return RequestFlowPaint.Pill(
                    graphics, sample, "Brush.Tone." + tone + "Background", "Brush.Tone." + tone + "Text", "Brush.Tone.Square" + tone,
                    left, this.Px(PillHeight), this.Px(PillPadX), baseline);
        }

        private float Chip(Graphics graphics, float left, int baseline)
        {
            Color ink = RequestFlowPaint.Token("Brush.Tone.FailText");
            float cap = RequestFlowPaint.Cap(RequestFlowPaint.EmPixels(graphics, ChipFont));
            float digits = Math.Max(RequestFlowPaint.Width(graphics, ChipDigits, ChipFont), RequestFlowPaint.Width(graphics, ChipSample, ChipFont));
            float width = (float)Math.Ceiling(cap + this.Px(ChipMarkGap) + digits + (this.Px(ChipPadX) * 2));
            int height = this.Px(ChipHeight);
            float top = baseline - cap - (float)Math.Floor((height - cap) / 2f);
            float content = cap + this.Px(ChipMarkGap) + RequestFlowPaint.Width(graphics, ChipSample, ChipFont);
            float x = left + (float)Math.Floor((width - content) / 2f);
            float inset = this.Px(ChipMarkInset);

            RequestFlowPaint.Fill(graphics, RequestFlowPaint.Token("Brush.Tone.FailBackground"), new RectangleF(left, top, width, height), height / 2f);

            using (Pen pen = new Pen(ink, ChipStroke * graphics.DpiX / 96f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawLine(pen, x + inset, baseline - cap + inset, x + cap - inset, baseline - inset);
                graphics.DrawLine(pen, x + cap - inset, baseline - cap + inset, x + inset, baseline - inset);
            }

            RequestFlowPaint.Left(graphics, ChipSample, ChipFont, ink, x + cap + this.Px(ChipMarkGap), baseline);
            return left + width;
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
    }
}
