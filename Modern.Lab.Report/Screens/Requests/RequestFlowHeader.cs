using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowHeader : Panel
    {
        internal const int PanelHeight = 80;
        private const int CardGap = 8;
        private const int Pad = 10;
        private const int Radius = 8;
        private const int BarHeight = 4;
        private const string Separator = " · ";

        private static readonly Font NumberFont = ModernFonts.Create(16d, true, FontStyle.Regular);
        private static readonly Font SmallFont = ModernFonts.Create(9d, false, FontStyle.Regular);
        private static readonly string[] FailLabels = { "chip fail", "lamella fail", "analysis fail" };

        private readonly Card[] cards = new Card[RequestFlowKpi.Captions.Length];

        internal RequestFlowHeader()
        {
            this.DoubleBuffered = true;

            for (int step = 0; step < this.cards.Length; step++)
            {
                this.cards[step] = new Card(RequestFlowKpi.Captions[step]);
            }

            this.Clear();
        }

        internal void Show(RequestFlowKpi kpi)
        {
            int requests = kpi.Requests;

            for (int step = 0; step < this.cards.Length; step++)
            {
                Card card = this.cards[step];
                int reached = kpi.RequestsReached(step);
                int now = kpi.RequestsHere(step);
                int over = kpi.RequestsOver(step);
                int failed = kpi.Failed(step);
                card.Value = Number(reached);
                card.Total = "/ " + Number(requests);
                card.Percent = requests > 0 ? Number((int)Math.Round(reached * 100d / requests, MidpointRounding.AwayFromZero)) + "%" : string.Empty;
                card.Share = requests > 0 ? (double)reached / requests : 0d;
                card.Warning = over > 0;
                card.Fail = failed > 0 ? Number(failed) + " " + FailLabels[step - RequestFlowKpi.PrepStep] : string.Empty;
                card.Notes.Clear();

                if (now > 0)
                {
                    card.Notes.Add(new Note(Number(now) + " now", NoteKind.Plain));
                }

                if (over > 0)
                {
                    card.Notes.Add(new Note(Number(over) + " over " + Number(RequestFlowRows.OverHours / 24) + "d", NoteKind.Warning));
                }
            }

            this.Invalidate();
        }

        internal void Clear()
        {
            foreach (Card card in this.cards)
            {
                card.Value = "–";
                card.Total = string.Empty;
                card.Percent = string.Empty;
                card.Share = 0d;
                card.Warning = false;
                card.Fail = string.Empty;
                card.Notes.Clear();
            }

            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int gap = this.Px(CardGap);
            int width = Math.Max(0, (this.ClientSize.Width - (gap * (this.cards.Length - 1))) / this.cards.Length);
            int x = 0;

            foreach (Card card in this.cards)
            {
                this.DrawCard(graphics, card, new Rectangle(x, 0, width, this.ClientSize.Height - 1));
                x += width + gap;
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            this.Invalidate();
        }

        private void DrawCard(Graphics graphics, Card card, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            Color fill = card.Warning ? Token("Brush.WarningBackground", ModernTheme.SurfaceAlt) : ModernTheme.Surface;
            Color edge = card.Warning ? Token("Brush.WarningText", ModernTheme.Border) : ModernTheme.BorderSubtle;

            using (GraphicsPath path = Rounded(bounds, this.Px(Radius)))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(edge))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            int pad = this.Px(Pad);
            int left = bounds.Left + pad;
            int inner = Math.Max(0, bounds.Width - (pad * 2));
            int top = bounds.Top + this.Px(7);
            int titleHeight = this.Px(16);
            Size percentSize = card.Percent.Length > 0 ? TextRenderer.MeasureText(graphics, card.Percent, SmallFont, Size.Empty, TextFormatFlags.NoPadding) : Size.Empty;

            DrawText(graphics, card.Title, ModernFonts.BodyStrong, ModernTheme.TextPrimary,
                    new Rectangle(left, top, Math.Max(0, inner - percentSize.Width - this.Px(4)), titleHeight), TextFormatFlags.Left);

            if (percentSize.Width > 0)
            {
                DrawText(graphics, card.Percent, SmallFont, ModernTheme.TextSecondary,
                        new Rectangle(left + inner - percentSize.Width, top, percentSize.Width, titleHeight), TextFormatFlags.Left);
            }

            int numberTop = top + titleHeight;
            int numberHeight = this.Px(26);
            Size numberSize = TextRenderer.MeasureText(graphics, card.Value, NumberFont, Size.Empty, TextFormatFlags.NoPadding);
            DrawText(graphics, card.Value, NumberFont, ModernTheme.TextPrimary, new Rectangle(left, numberTop, Math.Min(inner, numberSize.Width), numberHeight), TextFormatFlags.Left);

            if (card.Total.Length > 0)
            {
                int totalLeft = left + numberSize.Width + this.Px(4);
                DrawText(graphics, card.Total, ModernFonts.Body, ModernTheme.TextSecondary,
                        new Rectangle(totalLeft, numberTop + this.Px(2), Math.Max(0, left + inner - totalLeft), numberHeight), TextFormatFlags.Left);
            }

            Rectangle bar = new Rectangle(left, numberTop + numberHeight + this.Px(3), inner, this.Px(BarHeight));
            this.DrawBar(graphics, card, bar);
            this.DrawNotes(graphics, card, new Rectangle(left, bar.Bottom + this.Px(4), inner, this.Px(16)));
        }

        private void DrawBar(Graphics graphics, Card card, Rectangle bar)
        {
            if (bar.Width <= 0)
            {
                return;
            }

            using (SolidBrush track = new SolidBrush(ModernTheme.BorderSubtle))
            using (SolidBrush brush = new SolidBrush(ModernTheme.Accent))
            {
                graphics.FillRectangle(track, bar);
                graphics.FillRectangle(brush, new Rectangle(bar.Left, bar.Top, (int)Math.Round(bar.Width * Math.Max(0d, Math.Min(1d, card.Share))), bar.Height));
            }
        }

        private void DrawNotes(Graphics graphics, Card card, Rectangle bounds)
        {
            int right = bounds.Right;

            if (card.Fail.Length > 0)
            {
                int failWidth = Math.Min(Measure(graphics, card.Fail), bounds.Width);
                DrawText(graphics, card.Fail, SmallFont, Token("Brush.ErrorText", ModernTheme.RequiredRed),
                        new Rectangle(bounds.Right - failWidth, bounds.Top, failWidth, bounds.Height), TextFormatFlags.Left);
                right = bounds.Right - failWidth - this.Px(6);
            }

            int ellipsis = Measure(graphics, "…");
            int gap = this.Px(3);
            int total = 0;

            for (int index = 0; index < card.Notes.Count; index++)
            {
                total += (index > 0 ? Measure(graphics, Separator) : 0) + Measure(graphics, card.Notes[index].Text);
            }

            int limit = bounds.Left + total <= right ? right : right - ellipsis - gap;
            int x = bounds.Left;

            for (int index = 0; index < card.Notes.Count; index++)
            {
                Note note = card.Notes[index];
                string separator = index > 0 ? Separator : string.Empty;
                int separatorWidth = separator.Length > 0 ? Measure(graphics, separator) : 0;
                int width = Measure(graphics, note.Text);
                Color color = note.Kind == NoteKind.Warning ? Token("Brush.WarningText", ModernTheme.TextSecondary) : ModernTheme.TextSecondary;

                if (x + separatorWidth + width <= limit)
                {
                    DrawText(graphics, separator, SmallFont, ModernTheme.TextSecondary, new Rectangle(x, bounds.Top, separatorWidth, bounds.Height), TextFormatFlags.Left);
                    DrawText(graphics, note.Text, SmallFont, color, new Rectangle(x + separatorWidth, bounds.Top, width, bounds.Height), TextFormatFlags.Left);
                    x += separatorWidth + width;
                    continue;
                }

                int end = x + separatorWidth + width;

                if (end + ellipsis <= right)
                {
                    DrawText(graphics, separator, SmallFont, ModernTheme.TextSecondary, new Rectangle(x, bounds.Top, separatorWidth, bounds.Height), TextFormatFlags.Left);
                    DrawText(graphics, note.Text, SmallFont, color, new Rectangle(x + separatorWidth, bounds.Top, width, bounds.Height), TextFormatFlags.Left);
                    DrawText(graphics, "…", SmallFont, ModernTheme.TextSecondary,
                            new Rectangle(end + Math.Min(gap, right - end - ellipsis), bounds.Top, ellipsis, bounds.Height), TextFormatFlags.Left);
                    return;
                }

                int cut = Math.Min(width - 1, right - x - separatorWidth);

                if (cut >= ellipsis)
                {
                    DrawText(graphics, separator, SmallFont, ModernTheme.TextSecondary, new Rectangle(x, bounds.Top, separatorWidth, bounds.Height), TextFormatFlags.Left);
                    DrawText(graphics, note.Text, SmallFont, color, new Rectangle(x + separatorWidth, bounds.Top, cut, bounds.Height), TextFormatFlags.Left);
                }
                else if (right - x >= ellipsis)
                {
                    DrawText(graphics, "…", SmallFont, ModernTheme.TextSecondary,
                            new Rectangle(x + Math.Min(gap, right - x - ellipsis), bounds.Top, ellipsis, bounds.Height), TextFormatFlags.Left);
                }

                return;
            }
        }

        private static int Measure(Graphics graphics, string text)
        {
            return TextRenderer.MeasureText(graphics, text, SmallFont, Size.Empty, TextFormatFlags.NoPadding).Width;
        }

        private static void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle bounds, TextFormatFlags align)
        {
            if (string.IsNullOrEmpty(text) || bounds.Width <= 0)
            {
                return;
            }

            TextRenderer.DrawText(graphics, text, font, bounds, color,
                    align | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        private static GraphicsPath Rounded(Rectangle bounds, int radius)
        {
            int diameter = Math.Max(1, radius * 2);
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static Color Token(string key, Color fallback)
        {
            return ModernTokenColors.Get(key, fallback);
        }

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private enum NoteKind
        {
            Plain,
            Warning
        }

        private sealed class Note
        {
            internal Note(string text, NoteKind kind)
            {
                this.Text = text;
                this.Kind = kind;
            }

            internal string Text { get; private set; }

            internal NoteKind Kind { get; private set; }
        }

        private sealed class Card
        {
            private readonly List<Note> notes = new List<Note>();

            internal Card(string title)
            {
                this.Title = title;
            }

            internal string Title { get; private set; }

            internal string Value { get; set; }

            internal string Total { get; set; }

            internal string Percent { get; set; }

            internal double Share { get; set; }

            internal bool Warning { get; set; }

            internal string Fail { get; set; }

            internal List<Note> Notes
            {
                get { return this.notes; }
            }
        }
    }
}
