using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Modern.Lab.Controls.Wpf.Data;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class LabFrontDetailLine : Panel
    {
        internal const int PanelWidth = CardWidth + LeftGap;
        private const int CardWidth = 520;
        private const int LeftGap = 12;
        private const int PadX = 16;
        private const int HeadHeight = 44;
        private const int HeadBaseline = 28;
        private const int FieldHeight = 44;
        private const int FieldKeyBaseline = 12;
        private const int FieldValueBaseline = 30;
        private const int SectionTop = 3;
        private const int SectionHeadHeight = 34;
        private const int SectionBaseline = 24;
        private const int Columns = 4;
        private const int ColumnGap = 12;
        private const int StateGap = 8;
        private const int BottomPad = 4;
        private const int ContentHeight =
                HeadHeight + FieldHeight + (((SectionTop + SectionHeadHeight) + (FieldHeight * 2)) * 3)
                + (SectionTop + SectionHeadHeight + FieldHeight) + (SectionTop + SectionHeadHeight) + BottomPad;

        private static readonly Font SubFont = ModernFonts.Create(16d, false, FontStyle.Bold);
        private static readonly Font KeyFont = ModernFonts.Create(11.5d, false, FontStyle.Regular);

        private LabFrontDetailRows.Line line;

        internal LabFrontDetailLine()
        {
            this.DoubleBuffered = true;
            this.AutoScroll = true;
        }

        internal void SetLine(LabFrontDetailRows.Line value)
        {
            this.line = value;
            this.Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            this.AutoScrollMinSize = new Size(0, this.Px(ContentHeight));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.TranslateTransform(0f, this.AutoScrollPosition.Y);
            int left = this.Px(LeftGap);
            int width = Math.Max(0, this.ClientSize.Width - left);
            int height = Math.Max(this.ClientSize.Height, this.Px(ContentHeight));
            LabFrontDetailSummary.Card(graphics, new RectangleF(left, 0f, width, height), this.Px(LabFrontDetailSummary.CardRadius));

            if (this.line == null)
            {
                return;
            }

            GraphicsState state = graphics.Save();
            graphics.SetClip(new Rectangle(left + 1, 1, Math.Max(0, width - 2), Math.Max(0, height - 2)), CombineMode.Intersect);
            this.DrawHead(graphics);
            int top = this.Px(HeadHeight) + this.Px(FieldHeight);
            top = this.DrawJob(graphics, 0, top, null, string.Empty, new[] { "Target FOUP Id" }, new[] { this.line.TargetFoupId });
            top = this.DrawJob(
                    graphics, 1, top, "Judge", this.line.ChipJudge, new[] { "Target Tray Id", "Chip Lot Id", "Chip Id" },
                    new[] { this.line.TargetTrayId, this.line.ChipLotId, this.line.ChipId });
            top = this.DrawJob(
                    graphics, 2, top, "Judge", this.line.LamellaJudge, new[] { "Lamella Lot Id", "Lamella Id" },
                    new[] { this.line.LamellaLotId, this.line.LamellaId });
            top = this.DrawJob(graphics, 3, top, "Result", this.line.Result, new string[0], new string[0]);
            this.DrawScrap(graphics, top);
            graphics.Restore(state);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            this.AutoScrollMinSize = new Size(0, this.Px(ContentHeight));
            this.Invalidate();
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            this.Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            this.Invalidate();
        }

        private void DrawHead(Graphics graphics)
        {
            int baseline = this.Px(HeadBaseline);
            float x = RequestFlowPaint.Left(
                    graphics, this.line.SubNo.Length > 0 ? this.line.SubNo : LabFrontDetailRows.NoValue, SubFont, ModernTheme.TextPrimary,
                    this.InnerLeft(), baseline);

            if (this.line.Round.Length > 0)
            {
                LabFrontDetailSummary.RoundTag(
                        graphics, this, this.line.Round, x + this.Px(StateGap), LabFrontDetailSummary.BadgeLine(graphics, SubFont, baseline));
            }

            RequestFlowPaint.Right(graphics, "SubSerial No · Round", KeyFont, ModernTheme.TextSecondary, this.InnerRight(), baseline);
            int top = this.Px(HeadHeight);
            this.Field(graphics, "Wafer Id", this.line.WaferId, 0, 1, top);
            this.Field(graphics, "Sample", this.line.Sample, 1, 1, top);
            this.Field(graphics, "Recipe", this.line.Recipe, 2, 2, top);
        }

        private int DrawJob(Graphics graphics, int job, int top, string judgeKey, string judge, string[] keys, string[] values)
        {
            LabFrontDetailRows.Job item = this.line.Jobs[job];
            int baseline = this.DrawSection(graphics, top, RequestFlowRows.StepCaptions[LabFrontDetailRows.FirstJobStep + job]);
            float right = this.DrawState(graphics, item.Cell, this.InnerRight(), baseline);

            if (judgeKey != null)
            {
                this.DrawJudge(graphics, judgeKey, judge, right, baseline);
            }

            int fields = top + this.Px(SectionTop) + this.Px(SectionHeadHeight);
            this.Field(graphics, "Prep", item.Prep, 0, 1, fields);
            this.Field(graphics, "Start", item.Start, 1, 1, fields);
            this.Field(graphics, "End", item.End, 2, 1, fields);
            this.KeyAt(graphics, "Process Time", 3, 1, fields);
            LabFrontDetailSummary.Elapsed(
                    graphics, this, item.ProcessTime, RequestFlowPaint.Strong13, true, this.ColumnLeft(3), fields + this.Px(FieldValueBaseline));
            int next = fields + this.Px(FieldHeight);

            if (keys.Length == 0)
            {
                return next;
            }

            for (int index = 0; index < keys.Length; index++)
            {
                this.Field(graphics, keys[index], values[index], index, 1, next);
            }

            return next + this.Px(FieldHeight);
        }

        private void DrawScrap(Graphics graphics, int top)
        {
            int baseline = this.DrawSection(graphics, top, RequestFlowRows.StepCaptions[LabFrontDetailRows.ScrapStep]);
            bool none = this.line.Scrap == LabFrontDetailRows.NoValue;
            RequestFlowPaint.Right(
                    graphics, this.line.Scrap, RequestFlowPaint.Text13, none ? LabFrontDetailSummary.Dim : ModernTheme.TextPrimary,
                    this.InnerRight(), baseline);
        }

        private int DrawSection(Graphics graphics, int top, string name)
        {
            int left = this.Px(LeftGap) + 1;
            SmoothingMode mode = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.None;

            using (SolidBrush brush = new SolidBrush(ModernTheme.BorderSubtle))
            {
                graphics.FillRectangle(brush, left, top, Math.Max(0, this.ClientSize.Width - left - 1), 1);
            }

            graphics.SmoothingMode = mode;
            int baseline = top + this.Px(SectionBaseline);
            RequestFlowPaint.Left(graphics, name, RequestFlowPaint.Heavy13, ModernTheme.TextPrimary, this.InnerLeft(), baseline);
            return baseline;
        }

        private float DrawState(Graphics graphics, RequestFlowRows.StepCell cell, float right, int baseline)
        {
            int gap = this.Px(StateGap);

            if (cell.Minutes >= 0d)
            {
                float width = LabFrontDetailSummary.StayWidth(graphics, this, cell);
                LabFrontDetailSummary.Stay(graphics, this, cell, right - width, baseline);
                return right - width - gap;
            }

            if (cell.Tone == GridTones.Done)
            {
                float width = RequestFlowPaint.Width(graphics, RequestFlowRows.PassedMark, RequestFlowPaint.Text13);
                RequestFlowPaint.Left(
                        graphics, RequestFlowRows.PassedMark, RequestFlowPaint.Text13, RequestFlowPaint.Token("Brush.Trail.LegendText"),
                        right - width, baseline);
                return right - width - gap;
            }

            if (cell.Tone == GridTones.Fail)
            {
                float cap = LabFrontDetailSummary.CapOf(graphics, RequestFlowPaint.Text13);
                LabFrontDetailSummary.Cross(graphics, this, RequestFlowPaint.Token("Brush.Tone.FailText"), right - cap, baseline, cap);
                return right - cap - gap;
            }

            if (cell.Tone == GridTones.None)
            {
                float width = LabFrontDetailSummary.ChipWidth(graphics, this, cell.Text, false);
                LabFrontDetailSummary.Chip(graphics, this, cell.Text, "None", false, right - width, baseline);
                return right - width - gap;
            }

            return right;
        }

        private void DrawJudge(Graphics graphics, string key, string judge, float right, int baseline)
        {
            float x = right;

            if (judge.Length > 0)
            {
                bool failed = string.Equals(judge, RequestFlowRows.FailValue, StringComparison.Ordinal);
                x -= LabFrontDetailSummary.ChipWidth(graphics, this, judge, false);
                LabFrontDetailSummary.Chip(graphics, this, judge, failed ? "Fail" : "DoneChip", false, x, baseline);
            }
            else
            {
                x -= RequestFlowPaint.Width(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13);
                RequestFlowPaint.Left(graphics, LabFrontDetailRows.NoValue, RequestFlowPaint.Text13, LabFrontDetailSummary.Dim, x, baseline);
            }

            RequestFlowPaint.Right(
                    graphics, key, KeyFont, ModernTheme.TextSecondary, x - this.Px(LabFrontDetailSummary.ItemGap), baseline);
        }

        private void Field(Graphics graphics, string key, string value, int column, int span, int top)
        {
            this.KeyAt(graphics, key, column, span, top);
            LabFrontDetailSummary.Value(
                    graphics, value, RequestFlowPaint.Text13, this.ColumnLeft(column), top + this.Px(FieldValueBaseline), this.SpanWidth(span));
        }

        private void KeyAt(Graphics graphics, string key, int column, int span, int top)
        {
            LabFrontDetailSummary.Key(graphics, key, KeyFont, this.ColumnLeft(column), top + this.Px(FieldKeyBaseline), this.SpanWidth(span));
        }

        private float InnerLeft()
        {
            return this.Px(LeftGap) + this.Px(PadX);
        }

        private float InnerRight()
        {
            return this.ClientSize.Width - this.Px(PadX);
        }

        private float ColumnWidth()
        {
            return Math.Max(0f, (this.InnerRight() - this.InnerLeft() - (this.Px(ColumnGap) * (Columns - 1))) / Columns);
        }

        private float ColumnLeft(int column)
        {
            return this.InnerLeft() + (float)Math.Round(column * (this.ColumnWidth() + this.Px(ColumnGap)));
        }

        private float SpanWidth(int span)
        {
            return (this.ColumnWidth() * span) + (this.Px(ColumnGap) * (span - 1));
        }

        private int Px(int logical)
        {
            return LabFrontDetailSummary.Px(this, logical);
        }
    }
}
