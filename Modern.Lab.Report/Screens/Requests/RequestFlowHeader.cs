using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowHeader : Panel
    {
        internal const int PanelHeight = 74;
        private const int CardGap = 10;
        private const int PadX = 12;
        private const int Radius = 8;
        private const int TitleBaseline = 30;
        private const int SuffixGap = 3;
        private const int BarTop = 39;
        private const int BarHeight = 5;
        private const int SubBaseline = 61;
        private const string Separator = " · ";

        private static readonly string[] FailLabels = { "chip fail", "lamella fail", "analysis fail" };

        private readonly Card[] cards = new Card[RequestFlowKpi.Captions.Length];

        internal RequestFlowHeader()
        {
            this.DoubleBuffered = true;

            for (int step = 0; step < this.cards.Length; step++)
            {
                BarKind kind = step == RequestFlowKpi.ScrapStep ? BarKind.Scrap
                        : step >= RequestFlowKpi.PrepStep && step <= RequestFlowKpi.TemStep ? BarKind.Judged
                        : BarKind.Step;
                this.cards[step] = new Card(RequestFlowKpi.Captions[step], kind);
            }

            this.Clear();
        }

        internal int MinCardWidth { get; set; }

        internal int HeightFor(int width)
        {
            int rows = this.RowsFor(width);
            return (this.Px(PanelHeight) * rows) + (this.Px(CardGap) * (rows - 1));
        }

        private int RowsFor(int width)
        {
            if (this.MinCardWidth <= 0)
            {
                return 1;
            }

            int gap = this.Px(CardGap);
            double single = (width - (gap * (this.cards.Length - 1))) / (double)this.cards.Length;
            return single >= this.Px(this.MinCardWidth) ? 1 : 2;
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
                card.Share = requests > 0 ? (double)reached / requests : 0d;
                card.FailShare = requests > 0 ? Math.Min(card.Share, (double)kpi.RequestsFailed(step) / requests) : 0d;
                card.Over = over > 0;
                card.Fail = failed > 0 ? Number(failed) + " " + FailLabels[step - RequestFlowKpi.PrepStep] : string.Empty;
                card.Notes.Clear();

                if (requests > 0)
                {
                    card.Notes.Add(new Note(Number((int)Math.Round(reached * 100d / requests, MidpointRounding.AwayFromZero)) + "%", false, true));
                }

                if (now > 0)
                {
                    card.Notes.Add(new Note(Number(now) + " now", false, false));
                }

                if (over > 0)
                {
                    card.Notes.Add(new Note(Number(over) + " over " + Number(RequestFlowRows.OverHours / 24) + "d", true, false));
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
                card.Share = 0d;
                card.FailShare = 0d;
                card.Over = false;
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
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            int gap = this.Px(CardGap);
            int rows = this.RowsFor(this.ClientSize.Width);
            int perRow = (this.cards.Length + rows - 1) / rows;
            double width = Math.Max(0d, (this.ClientSize.Width - (gap * (perRow - 1))) / (double)perRow);

            for (int index = 0; index < this.cards.Length; index++)
            {
                int column = index % perRow;
                int top = (index / perRow) * (this.Px(PanelHeight) + gap);
                int left = (int)Math.Round(column * (width + gap));
                int right = (int)Math.Round((column * (width + gap)) + width);
                this.DrawCard(graphics, this.cards[index], new Rectangle(left, top, right - left, this.Px(PanelHeight)));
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

            Color fill = card.Over ? RequestFlowPaint.Token("Brush.Stat.OverBackground") : ModernTheme.Surface;
            Color edge = RequestFlowPaint.Token(card.Over ? "Brush.Stat.OverBorder" : "Brush.Stat.Border");

            using (GraphicsPath path = RequestFlowPaint.Rounded(
                    new RectangleF(bounds.Left + 0.5f, bounds.Top + 0.5f, bounds.Width - 1f, bounds.Height - 1f), this.Px(Radius)))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(edge))
            {
                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            int left = bounds.Left + 1 + this.Px(PadX);
            int right = bounds.Right - 1 - this.Px(PadX);
            int baseline = bounds.Top + this.Px(TitleBaseline);
            Font valueFont = RequestFlowPaint.Heavy22;
            string total = card.Total;
            float totalWidth = RequestFlowPaint.Width(graphics, total, RequestFlowPaint.Text13);
            float room = right - left;

            if (RequestFlowPaint.Width(graphics, card.Value, valueFont) + (totalWidth > 0f ? this.Px(SuffixGap) : 0) + totalWidth > room)
            {
                valueFont = RequestFlowPaint.Heavy13;

                if (RequestFlowPaint.Width(graphics, card.Value, valueFont) + (totalWidth > 0f ? this.Px(SuffixGap) : 0) + totalWidth > room)
                {
                    total = string.Empty;
                    totalWidth = 0f;
                }
            }

            float valueRight = right - totalWidth - (totalWidth > 0f ? this.Px(SuffixGap) : 0);
            float valueLeft = valueRight - RequestFlowPaint.Width(graphics, card.Value, valueFont);

            RequestFlowPaint.Clipped(
                    graphics, card.Title, RequestFlowPaint.Strong13, RequestFlowPaint.Token("Brush.Stat.Label"),
                    left, baseline, Math.Max(0f, valueLeft - this.Px(4) - left));
            RequestFlowPaint.Right(graphics, total, RequestFlowPaint.Text13, RequestFlowPaint.Token("Brush.Stat.Suffix"), right, baseline);
            RequestFlowPaint.Right(
                    graphics, card.Value, valueFont,
                    RequestFlowPaint.Token(card.Over ? "Brush.Stat.OverText" : "Brush.Stat.Number"), valueRight, baseline);

            this.DrawBar(graphics, card, new Rectangle(left, bounds.Top + this.Px(BarTop), Math.Max(0, right - left), this.Px(BarHeight)));
            this.DrawNotes(graphics, card, left, right, bounds.Top + this.Px(SubBaseline));
        }

        private void DrawBar(Graphics graphics, Card card, Rectangle bar)
        {
            if (bar.Width <= 0)
            {
                return;
            }

            using (GraphicsPath track = RequestFlowPaint.Rounded(bar, bar.Height / 2f))
            using (SolidBrush back = new SolidBrush(RequestFlowPaint.Token("Brush.Stat.Track")))
            {
                graphics.FillPath(back, track);
                GraphicsState state = graphics.Save();
                graphics.SetClip(track, CombineMode.Intersect);
                int filled = (int)Math.Round(bar.Width * Math.Max(0d, Math.Min(1d, card.Share)));
                int failed = card.Kind == BarKind.Judged ? (int)Math.Round(bar.Width * Math.Max(0d, Math.Min(card.Share, card.FailShare))) : 0;
                string key = card.Kind == BarKind.Scrap ? "Brush.Stat.BarDone"
                        : card.Kind == BarKind.Judged ? "Brush.Stat.BarPass"
                        : card.Over ? "Brush.Stat.BarOver"
                        : "Brush.Stat.BarBlue";

                using (SolidBrush brush = new SolidBrush(RequestFlowPaint.Token(key)))
                {
                    graphics.FillRectangle(brush, new Rectangle(bar.Left, bar.Top, filled - failed, bar.Height));
                }

                if (failed > 0)
                {
                    using (SolidBrush brush = new SolidBrush(RequestFlowPaint.Token("Brush.Stat.BarFail")))
                    {
                        graphics.FillRectangle(brush, new Rectangle(bar.Left + filled - failed, bar.Top, failed, bar.Height));
                    }
                }

                graphics.Restore(state);
            }
        }

        private void DrawNotes(Graphics graphics, Card card, int left, int edge, int baseline)
        {
            Font font = RequestFlowPaint.Text12;
            Color plain = RequestFlowPaint.Token("Brush.Stat.Sub");
            float right = edge;

            if (card.Fail.Length > 0)
            {
                float failWidth = Math.Min(RequestFlowPaint.Width(graphics, card.Fail, font), edge - left);
                RequestFlowPaint.Clipped(graphics, card.Fail, font, RequestFlowPaint.Token("Brush.Stat.FailText"), edge - failWidth, baseline, failWidth);
                right = edge - failWidth - this.Px(6);
            }

            float ellipsis = RequestFlowPaint.Width(graphics, "…", font);
            int gap = this.Px(3);
            List<Note> notes = new List<Note>(card.Notes);
            float total = this.NotesWidth(graphics, notes, font);

            if (left + total > right && notes.Count > 1 && notes[0].Percent)
            {
                notes.RemoveAt(0);
                total = this.NotesWidth(graphics, notes, font);
            }

            float limit = left + total <= right ? right : right - ellipsis - gap;
            float x = left;

            for (int index = 0; index < notes.Count; index++)
            {
                Note note = notes[index];
                string separator = index > 0 ? Separator : string.Empty;
                float separatorWidth = RequestFlowPaint.Width(graphics, separator, font);
                float width = RequestFlowPaint.Width(graphics, note.Text, font);
                Color color = note.Warning ? RequestFlowPaint.Token("Brush.Stat.OverText") : plain;

                if (x + separatorWidth + width <= limit)
                {
                    RequestFlowPaint.Left(graphics, separator, font, plain, x, baseline);
                    RequestFlowPaint.Left(graphics, note.Text, font, color, x + separatorWidth, baseline);
                    x += separatorWidth + width;
                    continue;
                }

                float end = x + separatorWidth + width;

                if (end + ellipsis <= right)
                {
                    RequestFlowPaint.Left(graphics, separator, font, plain, x, baseline);
                    RequestFlowPaint.Left(graphics, note.Text, font, color, x + separatorWidth, baseline);
                    RequestFlowPaint.Left(graphics, "…", font, plain, end + Math.Min(gap, right - end - ellipsis), baseline);
                    return;
                }

                float cut = Math.Min(width - 1f, right - x - separatorWidth);

                if (cut >= ellipsis)
                {
                    RequestFlowPaint.Left(graphics, separator, font, plain, x, baseline);
                    RequestFlowPaint.Clipped(graphics, note.Text, font, color, x + separatorWidth, baseline, cut);
                }
                else if (right - x >= ellipsis)
                {
                    RequestFlowPaint.Left(graphics, "…", font, plain, x + Math.Min(gap, right - x - ellipsis), baseline);
                }

                return;
            }
        }

        private float NotesWidth(Graphics graphics, List<Note> notes, Font font)
        {
            float total = 0f;

            for (int index = 0; index < notes.Count; index++)
            {
                total += (index > 0 ? RequestFlowPaint.Width(graphics, Separator, font) : 0f) + RequestFlowPaint.Width(graphics, notes[index].Text, font);
            }

            return total;
        }

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private enum BarKind
        {
            Step,
            Judged,
            Scrap
        }

        private sealed class Note
        {
            internal Note(string text, bool warning, bool percent)
            {
                this.Text = text;
                this.Warning = warning;
                this.Percent = percent;
            }

            internal string Text { get; private set; }

            internal bool Warning { get; private set; }

            internal bool Percent { get; private set; }
        }

        private sealed class Card
        {
            private readonly List<Note> notes = new List<Note>();

            internal Card(string title, BarKind kind)
            {
                this.Title = title;
                this.Kind = kind;
            }

            internal string Title { get; private set; }

            internal BarKind Kind { get; private set; }

            internal string Value { get; set; }

            internal string Total { get; set; }

            internal double Share { get; set; }

            internal double FailShare { get; set; }

            internal bool Over { get; set; }

            internal string Fail { get; set; }

            internal List<Note> Notes
            {
                get { return this.notes; }
            }
        }
    }
}
