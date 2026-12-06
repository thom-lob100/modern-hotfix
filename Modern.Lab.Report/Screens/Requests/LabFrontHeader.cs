using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.WinForms.Controls.Hosting;

namespace Modern.Lab.Report
{
    internal sealed class LabFrontHeader : Panel
    {
        internal const int PanelHeight = SummaryHeight + RequestFlowHeader.PanelHeight;
        private const int SummaryHeight = 30;
        private const int SummaryBaseline = 19;
        private const int SummaryPadX = 2;
        private const int CardMinWidth = 124;
        private const string Separator = " · ";

        private readonly RequestFlowHeader cards = new RequestFlowHeader();
        private readonly List<Piece> pieces = new List<Piece>();

        internal LabFrontHeader()
        {
            this.DoubleBuffered = true;
            this.cards.MinCardWidth = CardMinWidth;
            this.Controls.Add(this.cards);
            this.Arrange();
        }

        internal void Show(RequestFlowKpi kpi, LabFrontRows.Totals totals)
        {
            this.cards.Show(kpi);
            this.pieces.Clear();
            this.Add(totals.Requests, totals.Requests == 1 ? " request" : " requests", Tint.Plain);
            this.Add(totals.Open, " open", Tint.Plain);
            this.Add(totals.Scrapped, " scrapped", Tint.Plain);
            this.Add(totals.Lots, totals.Lots == 1 ? " lot" : " lots", Tint.Plain);
            this.Add(totals.Over, " over " + Number(RequestFlowRows.OverHours / 24) + " days", totals.Over > 0 ? Tint.Over : Tint.Plain);

            string fails = totals.Fails == 1 ? " fail" : " fails";

            if (totals.Fails > 0)
            {
                fails += " (" + Number(totals.ChipFails) + " chip" + Separator + Number(totals.LamellaFails) + " lamella" + Separator
                        + Number(totals.AnalysisFails) + " analysis)";
            }

            this.Add(totals.Fails, fails, totals.Fails > 0 ? Tint.Fail : Tint.Plain);
            this.Invalidate();
        }

        internal void Clear()
        {
            this.cards.Clear();
            this.pieces.Clear();
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int baseline = this.Px(SummaryBaseline);
            float x = this.Px(SummaryPadX);
            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(0, 0, this.ClientSize.Width, this.Px(SummaryHeight)));

            for (int index = 0; index < this.pieces.Count; index++)
            {
                Piece piece = this.pieces[index];
                Color color = RequestFlowPaint.Token(
                        piece.Tint == Tint.Over ? "Brush.Stat.OverText" : piece.Tint == Tint.Fail ? "Brush.Stat.FailText" : "Brush.Stat.Label");

                if (index > 0)
                {
                    x = RequestFlowPaint.Left(graphics, Separator, RequestFlowPaint.Text13, RequestFlowPaint.Token("Brush.Stat.Sub"), x, baseline);
                }

                x = RequestFlowPaint.Left(
                        graphics, piece.Count, RequestFlowPaint.Heavy13,
                        piece.Tint == Tint.Plain ? RequestFlowPaint.Token("Brush.Stat.Number") : color, x, baseline);
                x = RequestFlowPaint.Left(graphics, piece.Text, RequestFlowPaint.Text13, color, x, baseline);
            }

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
            int top = this.Px(SummaryHeight);
            int width = this.ClientSize.Width;
            int height = this.cards.HeightFor(width);
            this.cards.SetBounds(0, top, width, height);

            if (this.Height != top + height)
            {
                this.Height = top + height;
            }
        }

        private void Add(int count, string text, Tint tint)
        {
            this.pieces.Add(new Piece(Number(count), text, tint));
        }

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private enum Tint
        {
            Plain,
            Over,
            Fail
        }

        private sealed class Piece
        {
            internal Piece(string count, string text, Tint tint)
            {
                this.Count = count;
                this.Text = text;
                this.Tint = tint;
            }

            internal string Count { get; private set; }

            internal string Text { get; private set; }

            internal Tint Tint { get; private set; }
        }
    }
}
