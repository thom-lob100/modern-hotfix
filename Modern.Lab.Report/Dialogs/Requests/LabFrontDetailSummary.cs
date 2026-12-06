using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class LabFrontDetailSummary : Panel
    {
        internal const int CardRadius = 8;
        internal const int ItemGap = 6;
        internal const string RunningNote = "so far";
        private const int BottomGap = 10;
        private const int PadX = 16;
        private const int PadTop = 12;
        private const int RowHeight = 48;
        private const int KeyBaseline = 12;
        private const int ValueBaseline = 34;
        private const int Columns = 8;
        private const int ColumnGap = 6;
        private const int FailsColumn = 4;
        private const int ScrapColumn = 5;
        private const int NowColumn = 6;
        private const int BlockGap = 16;
        private const int ContinueHeight = 26;
        private const int TagHeight = 20;
        private const int TagPadX = 6;
        private const int TagMinWidth = 34;
        private const int TagRadius = 4;
        private const int ChipHeight = 18;
        private const int ChipPadX = 8;
        private const int ChipMarkGap = 5;
        private const int ChipMarkInset = 1;
        private const float ChipStroke = 1.5f;
        private const int PillHeight = 21;
        private const int PillPadX = 9;
        private const int TitleBaseline = 25;
        private const int TitleGap = 10;
        private const int LegendBaseline = 33;
        private const int LegendGap = 12;
        private const string Separator = " · ";

        private static readonly Font TagFont = ModernFonts.Create(12d, true, FontStyle.Regular);
        private static readonly Font TitleFont = ModernFonts.Create(20d, false, FontStyle.Bold);

        private LabFrontDetailRows.Detail detail;

        internal LabFrontDetailSummary()
        {
            this.DoubleBuffered = true;
        }

        internal static Color Dim
        {
            get { return RequestFlowPaint.Token("Brush.TextPlaceholder"); }
        }

        internal void SetDetail(LabFrontDetailRows.Detail value)
        {
            this.detail = value;
            this.Arrange();
            this.Invalidate();
        }

        internal static int Px(Control owner, int logical)
        {
            return ScreenDpi.Scale(owner, logical);
        }

        internal static void Card(Graphics graphics, RectangleF bounds, float radius)
        {
            RequestFlowPaint.Fill(graphics, ModernTheme.BorderSubtle, bounds, radius);
            RequestFlowPaint.Fill(graphics, ModernTheme.Surface, RectangleF.Inflate(bounds, -1f, -1f), Math.Max(0f, radius - 1f));
        }

        internal static void Key(Graphics graphics, string text, Font font, float left, int baseline, float width)
        {
            RequestFlowPaint.Clipped(graphics, text, font, ModernTheme.TextSecondary, left, baseline, width);
        }

        internal static void Value(Graphics graphics, string text, Font font, float left, int baseline, float width)
        {
            bool none = string.IsNullOrEmpty(text) || text == LabFrontDetailRows.NoValue;
            RequestFlowPaint.Clipped(
                    graphics, none ? LabFrontDetailRows.NoValue : text, none ? RequestFlowPaint.Text13 : font,
                    none ? Dim : ModernTheme.TextPrimary, left, baseline, width);
        }

        internal static float Elapsed(
                Graphics graphics, Control owner, LabFrontDetailRows.Lapse lapse, Font font, bool tinted, float left, int baseline)
        {
            if (!lapse.HasValue)
            {
                return RequestFlowPaint.Left(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13, Dim, left, baseline);
            }

            Color color = tinted && lapse.Running ? RequestFlowPaint.Token("Brush.Tone.RunText") : ModernTheme.TextPrimary;
            float x = RequestFlowPaint.Left(graphics, lapse.Text, font, color, left, baseline);

            return lapse.Running
                    ? RequestFlowPaint.Left(
                            graphics, RunningNote, RequestFlowPaint.Text12, ModernTheme.TextSecondary, x + Px(owner, ItemGap), baseline)
                    : x;
        }

        internal static float RoundTag(Graphics graphics, Control owner, string round, float left, int baseline)
        {
            string tone = RequestFlowRows.RoundTone(round);
            return Badge(graphics, owner, round, tone == GridTones.Tag2 ? "Tag2" : tone == GridTones.Tag3 ? "Tag3" : "Tag", false, false, left, baseline);
        }

        internal static float Chip(Graphics graphics, Control owner, string text, string name, bool crossed, float left, int baseline)
        {
            return Badge(graphics, owner, text, name, true, crossed, left, baseline);
        }

        internal static float ChipWidth(Graphics graphics, Control owner, string text, bool crossed)
        {
            return BadgeWidth(graphics, owner, text, true, crossed);
        }

        internal static float Stay(Graphics graphics, Control owner, RequestFlowRows.StepCell cell, float left, int baseline)
        {
            string name = cell.Tone == GridTones.Over ? "Over" : "Run";
            return RequestFlowPaint.Pill(
                    graphics, cell.Text, "Brush.Tone." + name + "Background", "Brush.Tone." + name + "Text", "Brush.Tone.Square" + name,
                    left, Px(owner, PillHeight), Px(owner, PillPadX), baseline);
        }

        internal static float StayWidth(Graphics graphics, Control owner, RequestFlowRows.StepCell cell)
        {
            return RequestFlowPaint.MarkedWidth(graphics, cell.Text, RequestFlowPaint.Text13) + (Px(owner, PillPadX) * 2);
        }

        internal static float CapOf(Graphics graphics, Font font)
        {
            return RequestFlowPaint.Cap(RequestFlowPaint.EmPixels(graphics, font));
        }

        internal static void Cross(Graphics graphics, Control owner, Color color, float left, int baseline, float cap)
        {
            float inset = Px(owner, ChipMarkInset);

            using (Pen pen = new Pen(color, ChipStroke * graphics.DpiX / 96f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                graphics.DrawLine(pen, left + inset, baseline - cap + inset, left + cap - inset, baseline - inset);
                graphics.DrawLine(pen, left + cap - inset, baseline - cap + inset, left + inset, baseline - inset);
            }
        }

        internal static void PaintTitle(Graphics graphics, Control owner, string serialNo, bool done)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            int baseline = Px(owner, TitleBaseline);
            float x = RequestFlowPaint.Left(graphics, "Request " + serialNo, TitleFont, ModernTheme.TextPrimary, 0f, baseline);
            Badge(
                    graphics, owner, done ? "Done" : "Open", done ? "None" : "Run", true, false, x + Px(owner, TitleGap),
                    BadgeLine(graphics, TitleFont, baseline));
        }

        internal static float TitleWidth(Graphics graphics, Control owner, string serialNo, bool done)
        {
            return RequestFlowPaint.Width(graphics, "Request " + serialNo, TitleFont) + Px(owner, TitleGap)
                    + BadgeWidth(graphics, owner, done ? "Done" : "Open", true, false);
        }

        internal static int BadgeLine(Graphics graphics, Font beside, int baseline)
        {
            return baseline - (int)Math.Round((CapOf(graphics, beside) - CapOf(graphics, TagFont)) / 2f);
        }

        internal static void PaintLegend(Graphics graphics, Control owner, int right)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            Color color = RequestFlowPaint.Token("Brush.Trail.LegendText");
            Font font = RequestFlowPaint.Text125;
            int baseline = Px(owner, LegendBaseline);
            int gap = Px(owner, LegendGap);
            string days = (RequestFlowRows.OverHours / 24).ToString(CultureInfo.InvariantCulture);
            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(0, 0, Math.Max(0, right - gap), owner.ClientSize.Height), CombineMode.Intersect);
            float x = RequestFlowPaint.Left(graphics, RequestFlowRows.PassedMark + " done", font, color, 0f, baseline) + gap;
            x = Sample(graphics, owner, RequestFlowRows.RunningMark + " running", "Run", x, baseline) + gap;
            x = Sample(graphics, owner, RequestFlowRows.WaitingMark + " waiting", "Run", x, baseline) + gap;
            x = Sample(graphics, owner, RequestFlowRows.WaitingMark + " over " + days + " days", "Over", x, baseline) + gap;
            x = Badge(graphics, owner, "fail", "Fail", true, true, x, baseline) + gap;
            RequestFlowPaint.Left(
                    graphics, "Pill = time at step (waiting included)" + Separator + "Process Time = Start → End", font, color, x, baseline);
            graphics.Restore(state);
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
            int counts = this.MeasureCounts(graphics);
            int height = this.CardHeightFor(counts);
            Card(graphics, new RectangleF(0f, 0f, width, height), Px(this, CardRadius));

            if (this.detail == null)
            {
                return;
            }

            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(1, 1, Math.Max(0, width - 2), Math.Max(0, height - 2)), CombineMode.Intersect);
            this.DrawFacts(graphics);
            this.DrawCounts(graphics);
            this.DrawTimes(graphics, this.RowTop(1) + counts);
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

            int counts;

            using (Graphics graphics = this.CreateGraphics())
            {
                counts = this.MeasureCounts(graphics);
            }

            int height = this.CardHeightFor(counts) + Px(this, BottomGap);

            if (this.Height != height)
            {
                this.Height = height;
            }
        }

        private int CardHeightFor(int counts)
        {
            return this.RowTop(1) + counts + Px(this, RowHeight);
        }

        private int MeasureCounts(Graphics graphics)
        {
            if (this.detail == null)
            {
                return Px(this, RowHeight);
            }

            GraphicsState state = graphics.Save();
            graphics.SetClip(Rectangle.Empty);
            int height = this.DrawCounts(graphics);
            graphics.Restore(state);
            return height;
        }

        private void DrawFacts(Graphics graphics)
        {
            LabFrontDetailRows.Detail request = this.detail;
            string[] keys = { "Serial No", "Lot Id", "Request Date", "Sent At", "FOUP Id", "Arrived", "Accept Date", "Create Time" };
            string[] values =
            {
                request.SerialNo, request.LotId, request.RequestDate, request.SentAt, request.FoupId, request.Arrived, request.AcceptDate,
                request.CreateTime
            };

            for (int column = 0; column < keys.Length; column++)
            {
                this.KeyAt(graphics, keys[column], column, 0);
                Value(
                        graphics, values[column], column == 0 ? RequestFlowPaint.Heavy13 : RequestFlowPaint.Text13, this.ColumnLeft(column),
                        this.ValueLine(0), this.ValueWidth(1));
            }
        }

        private int DrawCounts(Graphics graphics)
        {
            LabFrontDetailRows.Detail request = this.detail;
            int top = this.RowTop(1);
            int baseline = this.ValueLine(1);
            int gap = Px(this, ItemGap);
            string[] keys = { "Round", "Wafers", "Chips", "Lamellas" };

            for (int column = 0; column < keys.Length; column++)
            {
                this.KeyAt(graphics, keys[column], column, 1);
            }

            float x = this.ColumnLeft(0);

            foreach (string round in request.Rounds)
            {
                x = RoundTag(graphics, this, round, x, baseline) + gap;
            }

            if (request.Rounds.Count == 0)
            {
                Value(graphics, string.Empty, RequestFlowPaint.Text13, x, baseline, this.ValueWidth(1));
            }

            Value(graphics, Number(request.Wafers), RequestFlowPaint.Text13, this.ColumnLeft(1), baseline, this.ValueWidth(1));
            Value(graphics, Number(request.Chips), RequestFlowPaint.Text13, this.ColumnLeft(2), baseline, this.ValueWidth(1));
            Value(graphics, Number(request.Lamellas), RequestFlowPaint.Text13, this.ColumnLeft(3), baseline, this.ValueWidth(1));

            Flow flow = new Flow(top);
            this.DrawFails(graphics, flow);
            this.DrawScrap(graphics, flow);
            this.DrawNow(graphics, flow);
            return flow.Top + Px(this, RowHeight) + flow.Extra - top;
        }

        private void DrawFails(Graphics graphics, Flow flow)
        {
            LabFrontDetailRows.Detail request = this.detail;
            int[] counts = { request.ChipFails, request.LamellaFails, request.AnalysisFails };
            string[] names = { " chip", " lamella", " analysis" };
            int gap = Px(this, ItemGap);
            List<string> chips = new List<string>();
            float content = 0f;

            for (int index = 0; index < counts.Length; index++)
            {
                if (counts[index] > 0)
                {
                    string chip = Number(counts[index]) + names[index];
                    content += (chips.Count > 0 ? gap : 0) + ChipWidth(graphics, this, chip, true);
                    chips.Add(chip);
                }
            }

            if (chips.Count == 0)
            {
                content = RequestFlowPaint.Width(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13);
            }

            float left = this.Place(graphics, flow, FailsColumn, "Fails", content);
            int baseline = flow.Top + Px(this, ValueBaseline);
            float x = left;

            foreach (string chip in chips)
            {
                x = Chip(graphics, this, chip, "Fail", true, x, baseline) + gap;
            }

            if (chips.Count == 0)
            {
                RequestFlowPaint.Left(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13, Dim, left, baseline);
            }
        }

        private void DrawScrap(Graphics graphics, Flow flow)
        {
            string text = Number(this.detail.ScrapDone) + "/" + Number(this.detail.ScrapAll);
            float left = this.Place(graphics, flow, ScrapColumn, "Scrap", RequestFlowPaint.Width(graphics, text, RequestFlowPaint.Text13));
            RequestFlowPaint.Left(graphics, text, RequestFlowPaint.Text13, ModernTheme.TextPrimary, left, flow.Top + Px(this, ValueBaseline));
        }

        private void DrawNow(Graphics graphics, Flow flow)
        {
            List<LabFrontDetailRows.Stay> now = this.detail.Now;
            int gap = Px(this, ItemGap);
            float right = this.ClientSize.Width - Px(this, PadX);
            float first = now.Count == 0
                    ? RequestFlowPaint.Width(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13)
                    : this.PieceWidth(graphics, now[0]);
            float left = this.Place(graphics, flow, NowColumn, "Now", first);
            int baseline = flow.Top + Px(this, ValueBaseline);

            if (now.Count == 0)
            {
                RequestFlowPaint.Left(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13, Dim, left, baseline);
                return;
            }

            float dot = RequestFlowPaint.Width(graphics, "·", RequestFlowPaint.Text13) + (gap * 2);
            float inner = Px(this, PadX);
            float start = left;
            float x = left;

            foreach (LabFrontDetailRows.Stay stay in now)
            {
                float width = this.PieceWidth(graphics, stay);
                bool leading = x <= start;

                if (!leading && x + dot + width > right)
                {
                    flow.Extra += Px(this, ContinueHeight);
                    baseline += Px(this, ContinueHeight);
                    start = start <= inner || left + width > right ? inner : left;
                    x = start;
                    leading = true;
                }

                if (!leading)
                {
                    x = RequestFlowPaint.Left(graphics, "·", RequestFlowPaint.Text13, Dim, x + gap, baseline) + gap;
                }

                x = RequestFlowPaint.Left(graphics, stay.Step, RequestFlowPaint.Text13, ModernTheme.TextPrimary, x, baseline) + gap;
                x = Stay(graphics, this, stay.Cell, x, baseline);
            }
        }

        private float PieceWidth(Graphics graphics, LabFrontDetailRows.Stay stay)
        {
            return RequestFlowPaint.Width(graphics, stay.Step, RequestFlowPaint.Text13) + Px(this, ItemGap) + StayWidth(graphics, this, stay.Cell);
        }

        private float Place(Graphics graphics, Flow flow, int column, string key, float content)
        {
            float inner = Px(this, PadX);
            float width = Math.Max(RequestFlowPaint.Width(graphics, key, RequestFlowPaint.Text12), content);
            float left = flow.Aligned ? Math.Max(this.ColumnLeft(column), flow.Next) : flow.Next;

            if (left > inner && left + width > this.ClientSize.Width - inner)
            {
                flow.Top += Px(this, RowHeight) + flow.Extra;
                flow.Extra = 0;
                flow.Aligned = false;
                left = inner;
            }

            flow.Next = left + width + Px(this, BlockGap);
            RequestFlowPaint.Left(graphics, key, RequestFlowPaint.Text12, ModernTheme.TextSecondary, left, flow.Top + Px(this, KeyBaseline));
            return left;
        }

        private void DrawTimes(Graphics graphics, int top)
        {
            LabFrontDetailRows.Detail request = this.detail;
            int baseline = top + Px(this, ValueBaseline);
            float next = 0f;

            for (int index = 0; index <= LabFrontDetailRows.JobCount; index++)
            {
                string key = index == 0
                        ? "Total Time" + Separator + "excl. Scrap"
                        : RequestFlowRows.StepCaptions[LabFrontDetailRows.FirstJobStep + index - 1] + " Time";
                float left = Math.Max(this.ColumnLeft(index), next);
                float keyRight = RequestFlowPaint.Left(
                        graphics, key, RequestFlowPaint.Text12, ModernTheme.TextSecondary, left, top + Px(this, KeyBaseline));
                float valueRight = Elapsed(
                        graphics, this, index == 0 ? request.TotalTime : request.JobTimes[index - 1],
                        index == 0 ? RequestFlowPaint.Heavy13 : RequestFlowPaint.Text13, index > 0, left, baseline);
                next = Math.Max(keyRight, valueRight) + Px(this, BlockGap);
            }
        }

        private void KeyAt(Graphics graphics, string text, int column, int row)
        {
            Key(graphics, text, RequestFlowPaint.Text12, this.ColumnLeft(column), this.RowTop(row) + Px(this, KeyBaseline), this.ValueWidth(1));
        }

        private int RowTop(int row)
        {
            return Px(this, PadTop) + (Px(this, RowHeight) * row);
        }

        private int ValueLine(int row)
        {
            return this.RowTop(row) + Px(this, ValueBaseline);
        }

        private float ColumnWidth()
        {
            return Math.Max(0f, (this.ClientSize.Width - (Px(this, PadX) * 2)) / (float)Columns);
        }

        private float ColumnLeft(int column)
        {
            return Px(this, PadX) + (float)Math.Round(column * this.ColumnWidth());
        }

        private float ValueWidth(int span)
        {
            return Math.Max(0f, (this.ColumnWidth() * span) - Px(this, ColumnGap));
        }

        private static float Sample(Graphics graphics, Control owner, string sample, string name, float left, int baseline)
        {
            return RequestFlowPaint.Pill(
                    graphics, sample, "Brush.Tone." + name + "Background", "Brush.Tone." + name + "Text", "Brush.Tone.Square" + name,
                    left, Px(owner, PillHeight), Px(owner, PillPadX), baseline);
        }

        private static float Badge(Graphics graphics, Control owner, string text, string name, bool round, bool crossed, float left, int baseline)
        {
            Color ink = RequestFlowPaint.Token("Brush.Tone." + name + "Text");
            float cap = CapOf(graphics, TagFont);
            float mark = crossed ? cap + Px(owner, ChipMarkGap) : 0f;
            float content = mark + RequestFlowPaint.Width(graphics, text, TagFont);
            float width = BadgeWidth(graphics, owner, text, round, crossed);
            int height = Px(owner, round ? ChipHeight : TagHeight);
            float top = baseline - cap - (float)Math.Floor((height - cap) / 2f);
            float x = left + (float)Math.Floor((width - content) / 2f);
            RequestFlowPaint.Fill(
                    graphics, RequestFlowPaint.Token("Brush.Tone." + name + "Background"), new RectangleF(left, top, width, height),
                    round ? height / 2f : Px(owner, TagRadius));

            if (crossed)
            {
                Cross(graphics, owner, ink, x, baseline, cap);
            }

            RequestFlowPaint.Left(graphics, text, TagFont, ink, x + mark, baseline);
            return left + width;
        }

        private static float BadgeWidth(Graphics graphics, Control owner, string text, bool round, bool crossed)
        {
            float mark = crossed ? CapOf(graphics, TagFont) + Px(owner, ChipMarkGap) : 0f;
            float width = mark + RequestFlowPaint.Width(graphics, text, TagFont) + (Px(owner, round ? ChipPadX : TagPadX) * 2);
            return (float)Math.Ceiling(round ? width : Math.Max(width, Px(owner, TagMinWidth)));
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private sealed class Flow
        {
            internal Flow(int top)
            {
                this.Top = top;
                this.Aligned = true;
            }

            internal int Top { get; set; }

            internal float Next { get; set; }

            internal int Extra { get; set; }

            internal bool Aligned { get; set; }
        }
    }
}
