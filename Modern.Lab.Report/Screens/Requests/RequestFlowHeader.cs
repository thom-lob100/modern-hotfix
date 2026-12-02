using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Input;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Controls.Input;
using Modern.Lab.WinForms.Controls.Layout;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowHeader : ModernCardPanel
    {
        internal const int FoldedHeight = 68;
        private const int ExpandedHeight = 172;
        private const int Side = 12;
        private const int Top = 8;
        private const int LineHeight = 22;
        private const int LineGap = 4;
        private const int BoxTop = 68;
        private const int BoxHeight = 76;
        private const int BoxGap = 6;
        private const int ButtonWidth = 92;
        private const int ButtonHeight = 24;
        private const string Separator = " · ";
        private const string Arrow = "  ›  ";

        private static readonly Font SmallFont = ModernFonts.Create(10d, false, FontStyle.Regular);
        private static readonly Font NumberFont = ModernFonts.Create(18d, true, FontStyle.Regular);
        private static readonly string[] FailNames = { "Chip fail", "Lamella fail", "Analysis fail" };

        private readonly ModernButton toggle = new ModernButton();
        private RequestFlowKpi kpi;
        private DateTime? updated;
        private bool expanded;

        internal RequestFlowHeader()
        {
            this.DoubleBuffered = true;
            this.toggle.Kind = ButtonKind.Subtle;
            this.toggle.Text = "Show flow";
            this.toggle.Click += this.OnToggleClick;
            this.Controls.Add(this.toggle);
        }

        internal void Show(RequestFlowKpi value, DateTime asOf)
        {
            this.kpi = value;
            this.updated = asOf;
            this.Invalidate();
        }

        internal void Clear()
        {
            this.kpi = null;
            this.updated = null;
            this.Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int width = this.Px(ButtonWidth);
            int height = this.Px(ButtonHeight);
            this.toggle.SetBounds(this.ClientSize.Width - this.Px(Side) - width, this.Px(Top) - this.Px(1), width, height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            int left = this.Px(Side);
            int right = this.toggle.Left - this.Px(Side);
            int lineHeight = this.Px(LineHeight);
            string updatedText = this.updated.HasValue ? "Updated " + RequestFlowRows.TimeText(this.updated) : string.Empty;
            Size updatedSize = TextRenderer.MeasureText(graphics, updatedText, ModernFonts.Body, Size.Empty, TextFormatFlags.NoPadding);
            right -= updatedText.Length > 0 ? updatedSize.Width : 0;
            this.DrawText(graphics, updatedText, ModernFonts.Body, ModernTheme.TextSecondary, new Rectangle(right, this.Px(Top), updatedSize.Width, lineHeight));
            this.DrawFlowLine(graphics, new Rectangle(left, this.Px(Top), Math.Max(0, right - left - this.Px(Side)), lineHeight));
            this.DrawTitleLine(graphics, new Rectangle(left, this.Px(Top + LineHeight + LineGap), this.ClientSize.Width - (left * 2), lineHeight));

            if (this.expanded)
            {
                this.DrawBoxes(graphics, new Rectangle(left, this.Px(BoxTop), this.ClientSize.Width - (left * 2), this.Px(BoxHeight)));
            }
        }

        private void OnToggleClick(object sender, EventArgs e)
        {
            this.expanded = !this.expanded;
            this.toggle.Text = this.expanded ? "Hide flow" : "Show flow";
            this.Height = this.Px(this.expanded ? ExpandedHeight : FoldedHeight);
            this.Invalidate();
        }

        private void DrawFlowLine(Graphics graphics, Rectangle bounds)
        {
            int x = bounds.Left;

            for (int stage = 0; stage < RequestFlowRows.StageCount; stage++)
            {
                string value = this.kpi == null ? "–"
                        : stage == 0 ? Number(this.kpi.Open) + " open"
                        : Number(this.kpi.NowAt(stage));
                x = this.DrawSegment(graphics, RequestFlowRows.StepNames[stage] + " ", ModernFonts.Body, ModernTheme.TextSecondary, x, bounds);
                x = this.DrawSegment(graphics, value, ModernFonts.BodyStrong, ModernTheme.TextPrimary, x, bounds);
                x = this.DrawSegment(graphics, Arrow, ModernFonts.Body, ModernTheme.TextSecondary, x, bounds);
            }

            x = this.DrawSegment(graphics, "Done ", ModernFonts.Body, ModernTheme.TextSecondary, x, bounds);
            x = this.DrawSegment(
                    graphics,
                    this.kpi == null ? "–" : Number(this.kpi.DoneRequests) + " of " + Number(this.kpi.Received),
                    ModernFonts.BodyStrong,
                    ModernTheme.TextPrimary,
                    x,
                    bounds);
            x += this.Px(Side * 2);

            for (int index = 0; index < FailNames.Length; index++)
            {
                int failed = this.kpi == null ? 0 : this.kpi.Failed(index);
                x = this.DrawSegment(graphics, (index > 0 ? Separator : string.Empty) + FailNames[index] + " ", ModernFonts.Body, ModernTheme.TextSecondary, x, bounds);
                x = this.DrawSegment(
                        graphics,
                        this.kpi == null ? "–" : Number(failed),
                        ModernFonts.BodyStrong,
                        failed > 0 ? ModernTheme.RequiredRed : ModernTheme.TextPrimary,
                        x,
                        bounds);
            }
        }

        private void DrawTitleLine(Graphics graphics, Rectangle bounds)
        {
            int x = this.DrawSegment(graphics, "Needs attention", ModernFonts.BodyLargeStrong, ModernTheme.TextPrimary, bounds.Left, bounds);

            if (this.kpi == null)
            {
                return;
            }

            x = this.DrawSegment(graphics, Separator + Number(this.kpi.Open) + " open", ModernFonts.Body, ModernTheme.TextSecondary, x, bounds);
            this.DrawSegment(
                    graphics,
                    Separator + Number(this.kpi.WithFail) + " with a fail",
                    ModernFonts.Body,
                    this.kpi.WithFail > 0 ? ModernTheme.RequiredRed : ModernTheme.TextSecondary,
                    x,
                    bounds);
        }

        private void DrawBoxes(Graphics graphics, Rectangle bounds)
        {
            int count = RequestFlowRows.StageCount + FailNames.Length + 1;
            int gap = this.Px(BoxGap);
            int width = Math.Max(0, (bounds.Width - (gap * (count - 1))) / count);
            int x = bounds.Left;

            for (int stage = 0; stage < RequestFlowRows.StageCount; stage++)
            {
                string number = this.kpi == null ? "–" : Number(stage == 0 ? this.kpi.Open : this.kpi.NowAt(stage));
                string first = this.kpi == null ? string.Empty
                        : stage == 0 ? "of " + Number(this.kpi.Received) + " open"
                        : "done " + Number(this.kpi.DoneAt(stage));
                string second = this.kpi == null || stage == 0 ? string.Empty : "med " + this.kpi.MedianAt(stage);
                this.DrawBox(graphics, new Rectangle(x, bounds.Top, width, bounds.Height), RequestFlowRows.StepNames[stage], number, ModernTheme.TextPrimary, first, second);
                x += width + gap;
            }

            for (int index = 0; index < FailNames.Length; index++)
            {
                int failed = this.kpi == null ? 0 : this.kpi.Failed(index);
                this.DrawBox(
                        graphics,
                        new Rectangle(x, bounds.Top, width, bounds.Height),
                        FailNames[index],
                        this.kpi == null ? "–" : Number(failed),
                        failed > 0 ? ModernTheme.RequiredRed : ModernTheme.TextPrimary,
                        this.kpi == null ? string.Empty : "pass " + this.kpi.Rate(index),
                        string.Empty);
                x += width + gap;
            }

            this.DrawBox(
                    graphics,
                    new Rectangle(x, bounds.Top, width, bounds.Height),
                    "Done",
                    this.kpi == null ? "–" : Number(this.kpi.DoneRequests),
                    ModernTheme.TextPrimary,
                    this.kpi == null ? string.Empty : "of " + Number(this.kpi.Received) + Separator + "lead " + this.kpi.LeadMedian(),
                    this.kpi == null ? string.Empty : "median · n=" + Number(this.kpi.LeadCount));

            if (this.kpi != null && this.kpi.Reversed > 0)
            {
                this.DrawText(
                        graphics,
                        "Dates out of order " + Number(this.kpi.Reversed),
                        SmallFont,
                        ModernTheme.TextSecondary,
                        new Rectangle(bounds.Left, bounds.Bottom + this.Px(LineGap), bounds.Width, this.Px(LineHeight)));
            }
        }

        private void DrawBox(Graphics graphics, Rectangle bounds, string title, string number, Color numberColor, string first, string second)
        {
            using (SolidBrush fill = new SolidBrush(ModernTheme.SurfaceAlt))
            using (Pen border = new Pen(ModernTheme.BorderSubtle))
            {
                graphics.FillRectangle(fill, bounds);
                graphics.DrawRectangle(border, bounds.Left, bounds.Top, bounds.Width - 1, bounds.Height - 1);
            }

            int pad = this.Px(6);
            int y = bounds.Top + this.Px(4);
            int inner = Math.Max(0, bounds.Width - (pad * 2));
            this.DrawText(graphics, title, SmallFont, ModernTheme.TextSecondary, new Rectangle(bounds.Left + pad, y, inner, this.Px(16)));
            y += this.Px(16);
            this.DrawText(graphics, number, NumberFont, numberColor, new Rectangle(bounds.Left + pad, y, inner, this.Px(26)));
            y += this.Px(26);
            this.DrawText(graphics, first, SmallFont, ModernTheme.TextSecondary, new Rectangle(bounds.Left + pad, y, inner, this.Px(14)));
            y += this.Px(14);
            this.DrawText(graphics, second, SmallFont, ModernTheme.TextSecondary, new Rectangle(bounds.Left + pad, y, inner, this.Px(14)));
        }

        private int DrawSegment(Graphics graphics, string text, Font font, Color color, int x, Rectangle bounds)
        {
            if (string.IsNullOrEmpty(text) || x >= bounds.Right)
            {
                return x;
            }

            Size size = TextRenderer.MeasureText(graphics, text, font, Size.Empty, TextFormatFlags.NoPadding);
            int width = Math.Min(size.Width, bounds.Right - x);
            this.DrawText(graphics, text, font, color, new Rectangle(x, bounds.Top, width, bounds.Height));
            return x + size.Width;
        }

        private void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle bounds)
        {
            if (string.IsNullOrEmpty(text) || bounds.Width <= 0)
            {
                return;
            }

            TextRenderer.DrawText(
                    graphics,
                    text,
                    font,
                    bounds,
                    color,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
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
