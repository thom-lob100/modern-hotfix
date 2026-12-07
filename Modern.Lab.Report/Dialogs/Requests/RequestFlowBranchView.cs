using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using Modern.Lab.Hosting.Schema;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Controls.Data;
using Modern.Lab.WinForms.Controls.Hosting;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal sealed class RequestFlowBranchView : Panel
    {
        private const int ColumnWidth = 294;
        private const int CardWidth = 270;
        private const int CardHeight = 44;
        private const int RowStep = 52;
        private const int WaferGap = 20;
        private const int HeadHeight = 50;
        private const int BandHeight = 36;
        private const int HeadNameRow = 30;
        private const int HeadWrapDrop = 20;
        private const int Left0 = 10;
        private const int LampSize = 24;
        private const TextFormatFlags LineFlags = TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine
                | TextFormatFlags.PreserveGraphicsTranslateTransform;

        private static readonly Dictionary<string, int[]> DigitBoxes = new Dictionary<string, int[]>(StringComparer.Ordinal);
        private static readonly object DigitGate = new object();
        private static readonly string[] HeadNames = { "Wafer", "Chip", "Lamella", "Analysis" };
        private static readonly string[] HeadSteps = { "Exchange", "Prep AH", "FIB AH", "TEM AH" };
        private static readonly string[] CountNotes = { string.Empty, " fail", " now" };

        private readonly List<Node> nodes = new List<Node>();
        private readonly List<Link> links = new List<Link>();
        private readonly int[][] headCounts = { new int[3], new int[3], new int[3], new int[3] };
        private int contentHeight;
        private int headDrop;
        private int dpi = 96;

        internal RequestFlowBranchView()
        {
            this.DoubleBuffered = true;
            this.AutoScroll = true;
            this.BackColor = ModernTheme.Surface;
        }

        internal void SetRequest(IList<DataRow> rows, DateTime asOf)
        {
            this.nodes.Clear();
            this.links.Clear();
            this.Build(rows ?? new List<DataRow>(), asOf);
            this.Arrange(ScreenDpi.Of(this));
            this.AutoScrollPosition = Point.Empty;
            this.Invalidate();
        }

        private void Arrange(int scale)
        {
            this.dpi = scale;
            this.headDrop = this.HeadsOverflow() ? HeadWrapDrop : 0;
            this.AutoScrollMinSize = new Size(this.Px(Left0 + (ColumnWidth * 3) + CardWidth + Left0), this.Px(HeadHeight + this.headDrop + this.contentHeight + 6));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int scale = ScreenDpi.Of(this);

            if (scale != this.dpi)
            {
                this.Arrange(scale);
                this.Invalidate();
            }

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(this.AutoScrollPosition.X, this.AutoScrollPosition.Y);
            Rectangle visible = e.ClipRectangle;
            visible.Offset(-this.AutoScrollPosition.X, -this.AutoScrollPosition.Y);
            this.DrawHeads(graphics);

            using (Pen pen = new Pen(Mix(RequestFlowPaint.Token("Brush.Tone.SquareDone"), ModernTheme.TextPrimary, 25), Math.Max(1f, this.Px(3) / 2f)))
            {
                foreach (Link link in this.links)
                {
                    int x1 = this.Px(link.FromX);
                    int y1 = this.Px(link.FromY + this.headDrop);
                    int x2 = this.Px(link.ToX);
                    int y2 = this.Px(link.ToY + this.headDrop);
                    int middle = x1 + ((x2 - x1) / 2);
                    graphics.DrawLines(pen, new[] { new Point(x1, y1), new Point(middle, y1), new Point(middle, y2), new Point(x2, y2) });
                }
            }

            foreach (Node node in this.nodes)
            {
                Rectangle bounds = new Rectangle(
                        this.Px(Left0 + (ColumnWidth * node.Column)), this.Px(node.Y + this.headDrop), this.Px(CardWidth), this.Px(CardHeight));

                if (bounds.IntersectsWith(visible))
                {
                    this.DrawCard(graphics, node, bounds);
                }
            }
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            this.Invalidate();
        }

        private void Build(IList<DataRow> rows, DateTime asOf)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<DataRow> all = new List<DataRow>(rows);
            List<string> rounds = new List<string>();

            foreach (KeyValuePair<string, List<DataRow>> round in RequestFlowRows.Rounds(all))
            {
                rounds.Add(round.Key);
            }

            DateTime? created = RequestFlowRows.FirstTime(all, entity.CreateTm);
            Dictionary<string, DateTime?> starts = new Dictionary<string, DateTime?>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, List<DataRow>> round in RequestFlowRows.Rounds(all))
            {
                starts[round.Key] = string.Equals(round.Key, rounds[0], StringComparison.Ordinal) ? created : RequestFlowRows.RoundStart(round.Value);
            }

            List<DataRow> leaves = Leaves(all);
            Dictionary<DataRow, int> ys = new Dictionary<DataRow, int>();
            int y = 0;
            string previousWafer = null;

            foreach (DataRow row in leaves)
            {
                string wafer = entity.WfId.Text(row);

                if (previousWafer != null && !string.Equals(wafer, previousWafer, StringComparison.Ordinal))
                {
                    y += WaferGap;
                }

                ys[row] = HeadHeight + y;
                y += RowStep;
                previousWafer = wafer;
            }

            this.contentHeight = y;
            Counts counts = new Counts();

            foreach (string wafer in Distinct(leaves, entity.WfId))
            {
                List<DataRow> waferRows = leaves.FindAll(delegate (DataRow row) { return string.Equals(entity.WfId.Text(row), wafer, StringComparison.Ordinal); });
                int waferY = (ys[waferRows[0]] + ys[waferRows[waferRows.Count - 1]]) / 2;
                List<string> texts = new List<string>();
                List<Kind> marks = new List<Kind>();
                Kind waferKind = Kind.Done;
                bool waferHollow = false;

                foreach (string round in rounds)
                {
                    DataRow first = waferRows.Find(delegate (DataRow row) { return string.Equals(entity.RemakeType.Text(row), round, StringComparison.Ordinal); });

                    if (first == null)
                    {
                        continue;
                    }

                    List<DataRow> roundRows = waferRows.FindAll(delegate (DataRow row)
                    {
                        return string.Equals(entity.RemakeType.Text(row), round, StringComparison.Ordinal);
                    });
                    DataRow exchanged = RequestFlowRows.StepRow(roundRows, 0);

                    if (exchanged == null && !string.Equals(round, rounds[0], StringComparison.Ordinal))
                    {
                        continue;
                    }

                    State state = StateOf(
                            exchanged ?? first, 0, starts[round],
                            exchanged != null ? HasFrom(exchanged, 1) : roundRows.Exists(delegate (DataRow row) { return HasFrom(row, 1); }), asOf);
                    texts.Add((string.Equals(round, rounds[0], StringComparison.Ordinal) ? string.Empty : round + " ")
                            + (state.Kind == Kind.Done && state.End.HasValue ? state.End.Value.ToString("MM-dd", CultureInfo.InvariantCulture) : state.Text));
                    waferKind = state.Kind == Kind.Done ? waferKind : state.Kind;
                    waferHollow = state.Kind == Kind.Done ? waferHollow : state.Hollow;

                    if (state.Kind != Kind.Done && RequestFlowPaint.MarkAt(state.Text, 0) >= 0)
                    {
                        marks.Add(state.Kind);
                    }
                }

                counts.Wafers += wafer.Length > 0 ? 1 : 0;
                string exchange = string.Join(" · ", texts.ToArray());
                this.nodes.Add(new Node(
                        0, waferY, wafer.Length > 0 ? wafer : "–", "Exchange", exchange, waferKind, waferHollow, string.Empty, marks.ToArray(),
                        texts.Count > 0 ? exchange.Length - texts[texts.Count - 1].Length : 0));

                foreach (List<DataRow> chipRows in RequestFlowRows.ChipGroups(waferRows))
                {
                    this.AddChip(chipRows, ys, waferY, rounds[0], asOf, counts);
                }
            }

            this.headCounts[0] = new[] { counts.Wafers, 0, 0 };
            this.headCounts[1] = new[] { counts.Chips, counts.ChipFail, counts.ChipNow };
            this.headCounts[2] = new[] { counts.Lamellas, counts.LamellaFail, counts.LamellaNow };
            this.headCounts[3] = new[] { counts.Analyses, counts.AnalysisFail, counts.AnalysisNow };
        }

        private void AddChip(List<DataRow> chipRows, Dictionary<DataRow, int> ys, int waferY, string firstRound, DateTime asOf, Counts counts)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            int chipY = (ys[chipRows[0]] + ys[chipRows[chipRows.Count - 1]]) / 2;
            DataRow prepared = RequestFlowRows.StepRow(chipRows, 1);
            DataRow shown = prepared ?? chipRows[0];
            string chipId = RequestFlowRows.ChipIdOf(chipRows);
            string chipRound = entity.RemakeType.Text(shown);
            bool oneRound = chipRows.TrueForAll(delegate (DataRow row) { return string.Equals(entity.RemakeType.Text(row), chipRound, StringComparison.Ordinal); });
            string tag = oneRound && !string.Equals(chipRound, firstRound, StringComparison.Ordinal) ? chipRound : string.Empty;
            this.links.Add(new Link(Left0 + CardWidth, waferY + (CardHeight / 2), Left0 + ColumnWidth, chipY + (CardHeight / 2)));
            State chip = StateOf(
                    shown, 1, RequestFlowRows.TimeOf(shown, RequestFlowRows.Jobs()[0][2]),
                    prepared != null ? HasFrom(prepared, 2) : chipRows.Exists(delegate (DataRow row) { return HasFrom(row, 2); }), asOf);
            string chipName = chipId.Length > 0
                    ? ShortId(chipId, entity.WfId.Text(shown))
                    : string.Join(", ", Distinct(chipRows, entity.ReqSubSerialNo).ToArray());
            this.nodes.Add(new Node(1, chipY, chipName, SampleLine(chipRows, entity.SampleNm.Text(chipRows[0])), chip.Body, chip.Kind, chip.Hollow, tag));

            if (RequestFlowRows.IsChip(chipRows))
            {
                counts.Chips++;
                counts.ChipFail += chip.Kind == Kind.Fail ? 1 : 0;
                counts.ChipNow += IsNow(chip.Kind) ? 1 : 0;
            }

            foreach (DataRow row in chipRows)
            {
                if (chipId.Length == 0 && !HasFrom(row, 2))
                {
                    continue;
                }

                string round = entity.RemakeType.Text(row);
                int rowY = ys[row];
                string sub = entity.ReqSubSerialNo.Text(row);
                string rowTag = tag.Length == 0 && !string.Equals(round, firstRound, StringComparison.Ordinal) ? round : string.Empty;
                this.links.Add(new Link(Left0 + ColumnWidth + CardWidth, chipY + (CardHeight / 2), Left0 + (ColumnWidth * 2), rowY + (CardHeight / 2)));
                bool started = HasFrom(row, 2) || RequestFlowRows.TimeOf(row, RequestFlowRows.Jobs()[2][0]).HasValue;
                bool waits = chip.Kind == Kind.Done && (string.Equals(round, firstRound, StringComparison.Ordinal) || RequestFlowRows.HasPrepWork(row));
                State lamella = started || waits
                        ? StateOf(row, 2, RequestFlowRows.TimeOf(row, RequestFlowRows.Jobs()[1][2]), HasFrom(row, 3), asOf)
                        : new State(Kind.NoResult, string.Empty, string.Empty, false, null);
                string lamellaId = entity.LamellaWfId.Text(row);
                this.nodes.Add(new Node(
                        2, rowY, lamellaId.Length > 0 ? ShortId(lamellaId, chipId) : RequestFlowRows.SkippedMark, sub, lamella.Body, lamella.Kind,
                        lamella.Hollow, rowTag));
                counts.Lamellas++;
                counts.LamellaFail += lamella.Kind == Kind.Fail ? 1 : 0;
                counts.LamellaNow += IsNow(lamella.Kind) ? 1 : 0;

                if (lamella.Kind != Kind.Done && !HasFrom(row, 3))
                {
                    continue;
                }

                this.links.Add(new Link(Left0 + (ColumnWidth * 2) + CardWidth, rowY + (CardHeight / 2), Left0 + (ColumnWidth * 3), rowY + (CardHeight / 2)));
                State analysis = StateOf(row, 3, lamella.End, false, asOf);
                string judged = entity.TemAnalysisRslt.Text(row);
                this.nodes.Add(new Node(
                        3, rowY, judged.Length > 0 ? judged : RequestFlowRows.SkippedMark, sub, analysis.Body, analysis.Kind, analysis.Hollow, string.Empty));
                counts.Analyses++;
                counts.AnalysisFail += analysis.Kind == Kind.Fail ? 1 : 0;
                counts.AnalysisNow += IsNow(analysis.Kind) ? 1 : 0;
            }
        }

        private static string ShortId(string id, string parent)
        {
            return parent.Length > 0 && id.Length > parent.Length + 1 && id.StartsWith(parent + "-", StringComparison.Ordinal)
                    ? id.Substring(parent.Length + 1)
                    : id;
        }

        private static string SampleLine(List<DataRow> chipRows, string sample)
        {
            List<string> recipes = Distinct(chipRows, Schemas.RequestReport.RecipeNm);
            recipes.RemoveAll(delegate (string value) { return value.Length == 0; });
            string recipe = string.Join(", ", recipes.ToArray());
            return sample.Length == 0 ? recipe : recipe.Length == 0 ? sample : sample + " · " + recipe;
        }

        private static List<DataRow> Leaves(List<DataRow> rows)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            List<DataRow> ordered = new List<DataRow>(rows);
            ordered.Sort(delegate (DataRow left, DataRow right)
            {
                int order = string.CompareOrdinal(entity.RemakeType.Text(left), entity.RemakeType.Text(right));
                return order != 0 ? order : string.CompareOrdinal(entity.ReqSubSerialNo.Text(left), entity.ReqSubSerialNo.Text(right));
            });
            List<DataRow> leaves = new List<DataRow>();

            foreach (string wafer in Distinct(ordered, entity.WfId))
            {
                List<DataRow> waferRows = ordered.FindAll(delegate (DataRow row) { return string.Equals(entity.WfId.Text(row), wafer, StringComparison.Ordinal); });

                foreach (List<DataRow> group in RequestFlowRows.ChipGroups(waferRows))
                {
                    leaves.AddRange(group);
                }
            }

            return leaves;
        }

        private static List<string> Distinct(List<DataRow> rows, Field field)
        {
            List<string> values = new List<string>();

            foreach (DataRow row in rows)
            {
                string value = field.Text(row);

                if (!values.Contains(value))
                {
                    values.Add(value);
                }
            }

            return values;
        }

        private static bool HasFrom(DataRow row, int job)
        {
            for (int index = job; index < RequestFlowRows.Jobs().Length; index++)
            {
                if (RequestFlowRows.HasStepData(row, index) || RequestFlowRows.TimeOf(row, RequestFlowRows.Jobs()[index][1]).HasValue)
                {
                    return true;
                }
            }

            return false;
        }

        private static State StateOf(DataRow row, int job, DateTime? previous, bool later, DateTime asOf)
        {
            Field[] fields = RequestFlowRows.Jobs()[job];
            DateTime? start = RequestFlowRows.TimeOf(row, fields[1]);
            DateTime? end = RequestFlowRows.TimeOf(row, fields[2]);
            Field judge = job == 0 ? null : RequestFlowRows.Judges()[job - 1];
            bool decided = judge == null ? end.HasValue : judge.Text(row).Length > 0;

            if (decided)
            {
                if (judge != null && RequestFlowRows.IsFail(row, judge))
                {
                    return new State(Kind.Fail, Marked(RequestFlowRows.FailedMark, end), Plain(end), false, end);
                }

                return new State(Kind.Done, Marked(RequestFlowRows.PassedMark, end), Plain(end), false, end);
            }

            if (end.HasValue)
            {
                return new State(Kind.NoResult, Plain(end), Plain(end), false, end);
            }

            if (later)
            {
                return new State(Kind.NoResult, RequestFlowRows.SkippedMark, RequestFlowRows.SkippedMark, false, null);
            }

            DateTime? scrapped = RequestFlowRows.TimeOf(row, Schemas.RequestReport.ScrapTm);

            if (scrapped.HasValue)
            {
                string scrap = "Scrap " + RequestFlowRows.TimeText(scrapped);
                return new State(Kind.NoResult, scrap, scrap, false, null);
            }

            DateTime? since = previous.HasValue ? previous : start;
            string mark = start.HasValue ? RequestFlowRows.RunningMark : RequestFlowRows.WaitingMark;

            if (!since.HasValue)
            {
                return new State(start.HasValue ? Kind.Running : Kind.Waiting, mark, string.Empty, !start.HasValue, null);
            }

            TimeSpan stay = asOf - since.Value;
            Kind kind = stay.TotalHours > RequestFlowRows.OverHours ? Kind.Over : start.HasValue ? Kind.Running : Kind.Waiting;
            string span = RequestFlowRows.SpanText(stay);
            return new State(kind, mark + " " + span, span, !start.HasValue, null);
        }

        private static string Plain(DateTime? time)
        {
            return time.HasValue ? RequestFlowRows.TimeText(time) : string.Empty;
        }

        private static string Marked(string mark, DateTime? time)
        {
            return time.HasValue ? mark + " " + RequestFlowRows.TimeText(time) : mark;
        }

        private static bool IsNow(Kind kind)
        {
            return kind == Kind.Running || kind == Kind.Waiting || kind == Kind.Over;
        }

        private bool HeadsOverflow()
        {
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
            {
                for (int index = 0; index < HeadNames.Length; index++)
                {
                    int need = TextWidth(screen, HeadNames[index], ModernFonts.BodyLargeStrong) + this.Px(7) + TextWidth(screen, HeadSteps[index], RequestFlowPaint.Text13)
                            + this.Px(5) + this.ChipsWidth(screen, index);

                    if (need > this.Px(CardWidth))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private int ChipsWidth(Graphics graphics, int index)
        {
            int width = 0;

            for (int part = 0; part < CountNotes.Length; part++)
            {
                int count = this.headCounts[index][part];

                if (part > 0 && count == 0)
                {
                    continue;
                }

                width += (width > 0 ? this.Px(5) : 0) + TextWidth(graphics, Number(count) + CountNotes[part], ModernFonts.BodyStrong) + this.Px(16);
            }

            return width;
        }

        private void DrawHeads(Graphics graphics)
        {
            Color band = RequestFlowPaint.Token("Brush.List.BandBackground");
            bool wrapped = this.headDrop > 0;
            Rectangle bar = new Rectangle(0, 0, Math.Max(this.ClientSize.Width, this.AutoScrollMinSize.Width), this.Px(BandHeight + this.headDrop));
            Rectangle nameRow = wrapped ? new Rectangle(bar.Left, bar.Top, bar.Width, this.Px(HeadNameRow)) : bar;
            Rectangle chipRow = Rectangle.FromLTRB(bar.Left, bar.Bottom - this.Px(BandHeight), bar.Right, bar.Bottom);
            PixelOffsetMode offset = graphics.PixelOffsetMode;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;

            using (SolidBrush fill = new SolidBrush(band))
            using (SolidBrush line = new SolidBrush(RequestFlowPaint.Token("Brush.List.BandLine")))
            {
                graphics.FillRectangle(fill, bar);
                graphics.FillRectangle(line, bar.Left, bar.Bottom - 1, bar.Width, 1);
            }

            int chipHeight = this.Px(18);

            for (int index = 0; index < HeadNames.Length; index++)
            {
                int left = this.Px(Left0 + (ColumnWidth * index));
                int edge = left + this.Px(CardWidth);
                int right = wrapped ? left + this.ChipsWidth(graphics, index) : edge;

                for (int part = CountNotes.Length - 1; part >= 0; part--)
                {
                    int count = this.headCounts[index][part];

                    if (part > 0 && count == 0)
                    {
                        continue;
                    }

                    string text = Number(count) + CountNotes[part];
                    Color back = RequestFlowPaint.Token(part == 1 ? "Brush.Tone.Red" : part == 2 ? "Brush.Tone.SquareRun" : "Brush.Tone.ChipBackground");
                    Color fore = part == 0 ? RequestFlowPaint.Token("Brush.Tone.ChipText") : ModernTheme.Surface;
                    int width = TextWidth(graphics, text, ModernFonts.BodyStrong) + this.Px(16);
                    Rectangle chip = new Rectangle(right - width, chipRow.Top + ((chipRow.Height - chipHeight) / 2), width, chipHeight);
                    RequestFlowPaint.Fill(graphics, back, chip, chip.Height / 2f);
                    DrawLine(graphics, text, ModernFonts.BodyStrong, fore, back, chip, TextFormatFlags.HorizontalCenter, chip.Bottom);
                    right = chip.Left - this.Px(5);
                }

                int nameWidth = TextWidth(graphics, HeadNames[index], ModernFonts.BodyLargeStrong);
                int stepLeft = left + nameWidth + this.Px(7);
                int stepRight = wrapped ? edge : right;
                DrawLine(
                        graphics, HeadNames[index], ModernFonts.BodyLargeStrong, ModernTheme.TextPrimary, band,
                        new Rectangle(left, nameRow.Top, nameWidth, nameRow.Height), TextFormatFlags.Left, nameRow.Bottom);
                DrawLine(
                        graphics, HeadSteps[index], RequestFlowPaint.Text13, RequestFlowPaint.Token("Brush.List.BandNote"), band,
                        new Rectangle(stepLeft, nameRow.Top, Math.Max(0, stepRight - stepLeft), nameRow.Height), TextFormatFlags.Left, nameRow.Bottom);
            }

            graphics.PixelOffsetMode = offset;
        }

        private void DrawCard(Graphics graphics, Node node, Rectangle bounds)
        {
            Color fill;
            Color edge;
            Color ident;
            Color when;
            Colors(node.Kind, out fill, out edge, out ident, out when);

            bool thin = node.Kind == Kind.Done || node.Kind == Kind.NoResult;
            int rim = thin ? 1 : Math.Max(2, this.Px(2));
            RectangleF frame = new RectangleF(bounds.Left + (rim / 2f), bounds.Top + (rim / 2f), bounds.Width - rim, bounds.Height - rim);
            int lamp = this.Px(LampSize);
            Rectangle lampBox = new Rectangle(bounds.Left + this.Px(9), bounds.Top + ((bounds.Height - lamp) / 2), lamp, lamp);
            PixelOffsetMode offset = graphics.PixelOffsetMode;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;

            using (GraphicsPath path = RequestFlowPaint.Rounded(frame, this.Px(8) - (rim / 2f)))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(edge, rim))
            {
                if (node.Kind == Kind.Waiting)
                {
                    pen.DashStyle = DashStyle.Dash;
                }

                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            DrawLamp(graphics, node, lampBox);
            graphics.PixelOffsetMode = offset;

            Font whenFont = thin ? RequestFlowPaint.Text13 : RequestFlowPaint.Heavy13;
            int left = lampBox.Right + this.Px(10);
            int right = bounds.Right - this.Px(12);
            int room = Math.Max(0, right - left);
            int gap = this.Px(8);
            int tagGap = node.Tag.Length > 0 ? this.Px(7) : 0;
            int tagWidth = node.Tag.Length > 0 ? TextWidth(graphics, node.Tag, ModernFonts.BodyStrong) + this.Px(14) : 0;
            int nameNeed = Math.Max(TextWidth(graphics, node.Ident, ModernFonts.BodyLargeStrong) + tagGap + tagWidth, TextWidth(graphics, node.Sub, ModernFonts.Body));
            int whenNeed = node.When.Length > 0 ? RestWidth(graphics, node.When, 0, whenFont, TextWidth(graphics, RequestFlowPaint.MarkSlot, whenFont)) : 0;
            int whenRoom = Math.Min(whenNeed, Math.Max(room - gap - nameNeed, (room * 45) / 100));
            int nameRoom = whenRoom > 0 ? Math.Max(0, room - gap - whenRoom) : room;
            int limit = bounds.Bottom - rim;
            int line = this.Px(17);
            int spare = bounds.Height - (line * 2);
            Rectangle first = node.Sub.Length > 0 ? new Rectangle(left, bounds.Top + (spare / 2), nameRoom, line) : new Rectangle(left, bounds.Top, nameRoom, bounds.Height);
            int identWidth = Math.Min(TextWidth(graphics, node.Ident, ModernFonts.BodyLargeStrong), Math.Max(0, nameRoom - tagGap - tagWidth));
            DrawLine(graphics, node.Ident, ModernFonts.BodyLargeStrong, ident, fill, new Rectangle(first.Left, first.Top, identWidth, first.Height), TextFormatFlags.Left, limit);

            if (node.Tag.Length > 0 && tagWidth <= nameRoom)
            {
                int tagHeight = this.Px(15);
                DrawTag(graphics, node.Tag, new Rectangle(first.Left + identWidth + tagGap, first.Top + ((first.Height - tagHeight) / 2), tagWidth, tagHeight));
            }

            if (node.Sub.Length > 0)
            {
                DrawLine(
                        graphics, node.Sub, ModernFonts.Body, node.Kind == Kind.Fail ? ident : RequestFlowPaint.Token("Brush.List.BandNote"), fill,
                        new Rectangle(left, first.Bottom + (spare % 2), nameRoom, line), TextFormatFlags.Left, limit);
            }

            if (whenRoom > 0)
            {
                DrawWhen(graphics, node, whenFont, when, fill, new Rectangle(right - whenRoom, bounds.Top, whenRoom, bounds.Height));
            }
        }

        private static void DrawTag(Graphics graphics, string text, Rectangle box)
        {
            Color back = RequestFlowPaint.Token("Brush.Tone.AddedText");
            PixelOffsetMode offset = graphics.PixelOffsetMode;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            RequestFlowPaint.Fill(graphics, back, box, box.Height / 2f);
            graphics.PixelOffsetMode = offset;
            DrawLine(graphics, text, ModernFonts.BodyStrong, ModernTheme.Surface, back, box, TextFormatFlags.HorizontalCenter, box.Bottom);
        }

        private static void DrawLamp(Graphics graphics, Node node, Rectangle box)
        {
            Color color = LampColor(node.Kind);
            float scale = box.Width / (float)LampSize;
            float stroke = 2f * scale;

            if (node.Hollow && IsNow(node.Kind))
            {
                using (Pen ring = new Pen(color, stroke))
                {
                    graphics.DrawEllipse(ring, box.Left + (stroke / 2f), box.Top + (stroke / 2f), box.Width - stroke, box.Height - stroke);
                }

                return;
            }

            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillEllipse(brush, box);
            }

            float x = box.Left;
            float y = box.Top;

            using (SolidBrush dot = new SolidBrush(ModernTheme.Surface))
            using (Pen pen = new Pen(ModernTheme.Surface, stroke))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (node.Kind)
                {
                    case Kind.Done:
                        graphics.DrawLines(pen, new[]
                        {
                            new PointF(x + (6.5f * scale), y + (12.5f * scale)),
                            new PointF(x + (10.5f * scale), y + (16.5f * scale)),
                            new PointF(x + (17.5f * scale), y + (8f * scale)),
                        });
                        break;
                    case Kind.Fail:
                        graphics.DrawLine(pen, x + (8f * scale), y + (8f * scale), x + (16f * scale), y + (16f * scale));
                        graphics.DrawLine(pen, x + (16f * scale), y + (8f * scale), x + (8f * scale), y + (16f * scale));
                        break;
                    case Kind.NoResult:
                        graphics.DrawLine(pen, x + (7.5f * scale), y + (12f * scale), x + (16.5f * scale), y + (12f * scale));
                        break;
                    default:
                        graphics.FillEllipse(dot, x + (7.5f * scale), y + (7.5f * scale), 9f * scale, 9f * scale);
                        break;
                }
            }
        }

        private static void Colors(Kind kind, out Color fill, out Color edge, out Color ident, out Color when)
        {
            switch (kind)
            {
                case Kind.Fail:
                    fill = Mix(ModernTheme.Surface, RequestFlowPaint.Token("Brush.Tone.FailBackground"), 70);
                    edge = RequestFlowPaint.Token("Brush.Tone.Red");
                    ident = RequestFlowPaint.Token("Brush.Tone.FailText");
                    when = ident;
                    break;
                case Kind.Running:
                case Kind.Waiting:
                    fill = Mix(ModernTheme.Surface, RequestFlowPaint.Token("Brush.Tone.RunBackground"), 50);
                    edge = RequestFlowPaint.Token("Brush.Tone.SquareRun");
                    ident = ModernTheme.TextPrimary;
                    when = RequestFlowPaint.Token("Brush.Tone.RunText");
                    break;
                case Kind.Over:
                    fill = Mix(ModernTheme.Surface, RequestFlowPaint.Token("Brush.Tone.OverBackground"), 50);
                    edge = RequestFlowPaint.Token("Brush.Tone.SquareOver");
                    ident = ModernTheme.TextPrimary;
                    when = RequestFlowPaint.Token("Brush.Tone.OverText");
                    break;
                case Kind.NoResult:
                    fill = ModernTheme.NeutralBackground;
                    edge = RequestFlowPaint.Token("Brush.Tone.SquareDone");
                    ident = ModernTheme.NeutralText;
                    when = ModernTheme.NeutralText;
                    break;
                default:
                    fill = ModernTheme.Surface;
                    edge = RequestFlowPaint.Token("Brush.Tone.SquareDone");
                    ident = ModernTheme.TextPrimary;
                    when = ModernTheme.NeutralText;
                    break;
            }
        }

        private static Color LampColor(Kind kind)
        {
            switch (kind)
            {
                case Kind.Fail:
                    return RequestFlowPaint.Token("Brush.Tone.Red");
                case Kind.Running:
                case Kind.Waiting:
                    return RequestFlowPaint.Token("Brush.Tone.SquareRun");
                case Kind.Over:
                    return RequestFlowPaint.Token("Brush.Tone.Over");
                case Kind.NoResult:
                    return RequestFlowPaint.Token("Brush.Tone.SquareScrap");
                default:
                    return Mix(RequestFlowPaint.Token("Brush.Trail.DoneText"), RequestFlowPaint.Token("Brush.Stat.BarPass"), 50);
            }
        }

        private static Color Mix(Color from, Color to, int percent)
        {
            return Color.FromArgb(
                    255,
                    from.R + (((to.R - from.R) * percent) / 100),
                    from.G + (((to.G - from.G) * percent) / 100),
                    from.B + (((to.B - from.B) * percent) / 100));
        }

        private const string Ellipsis = "\u2026";

        private static Color MarkColor(Kind kind)
        {
            return kind == Kind.Over
                    ? ModernTokenColors.Get("Brush.Tone.SquareOver", ModernTheme.TextPrimary)
                    : ModernTokenColors.Get("Brush.Tone.SquareRun", ModernTheme.Accent);
        }

        private static void DrawWhen(Graphics graphics, Node node, Font font, Color color, Color back, Rectangle bounds)
        {
            string text = node.When;

            if (RequestFlowPaint.MarkAt(text, 0) < 0)
            {
                DrawLine(graphics, text, font, color, back, bounds, TextFormatFlags.Left, bounds.Bottom);
                return;
            }

            int[] digits = DigitBox(font, color, back);
            int digitTop = DigitTop(bounds, digits);
            int slot = TextWidth(graphics, RequestFlowPaint.MarkSlot, font);
            int reserve = Math.Max(TextWidth(graphics, Ellipsis, font), TextWidth(graphics, "...", font));
            int left = bounds.Left;
            int start = 0;
            int order = 0;

            while (true)
            {
                int at = RequestFlowPaint.MarkAt(text, start);

                if (at < 0)
                {
                    break;
                }

                string head = text.Substring(start, at - start);
                int headWidth = TextWidth(graphics, head, font);
                bool last = at >= node.LastStateStart && RequestFlowPaint.MarkAt(text, at + 1) < 0;
                bool restFits = last || left + headWidth + slot + RestWidth(graphics, text, at + 1, font, slot) <= bounds.Right;

                if (left + headWidth + slot + (restFits ? 0 : reserve) > bounds.Right)
                {
                    DrawLine(
                            graphics, head.TrimEnd() + Ellipsis, font, color, back,
                            new Rectangle(left, bounds.Top, Math.Max(0, bounds.Right - left), bounds.Height), TextFormatFlags.Left, bounds.Bottom);
                    return;
                }

                DrawLine(graphics, head.TrimEnd(), font, color, back, new Rectangle(left, bounds.Top, headWidth, bounds.Height), TextFormatFlags.Left, bounds.Bottom);
                Kind kind = order < node.Marks.Length ? node.Marks[order] : node.Kind;
                RequestFlowPaint.MarkIn(graphics, text[at], MarkColor(kind), left + headWidth, slot, digitTop, digits[1]);
                left += headWidth + slot;
                start = at + 1;
                order++;
            }

            DrawLine(
                    graphics, text.Substring(start), font, color, back,
                    new Rectangle(left, bounds.Top, Math.Max(0, bounds.Right - left), bounds.Height), TextFormatFlags.Left, bounds.Bottom);
        }

        private static void DrawLine(Graphics graphics, string text, Font font, Color color, Color back, Rectangle box, TextFormatFlags align, int limit)
        {
            if (string.IsNullOrEmpty(text) || box.Width <= 0)
            {
                return;
            }

            int[] digits = DigitBox(font, color, back);
            int top = DigitTop(box, digits) - digits[0];
            int height = Math.Min(digits[2], limit - top);

            if (height <= 0)
            {
                return;
            }

            TextRenderer.DrawText(graphics, text, font, new Rectangle(box.Left, top, box.Width, height), color, LineFlags | align);
        }

        private static int Distance(Color left, Color right)
        {
            return Math.Abs(left.R - right.R) + Math.Abs(left.G - right.G) + Math.Abs(left.B - right.B);
        }

        private static int DigitTop(Rectangle box, int[] digits)
        {
            return box.Top + ((box.Height - digits[1]) / 2);
        }

        private static int[] DigitBox(Font font, Color color, Color back)
        {
            Color ink = Color.FromArgb(255, color);
            Color ground = Color.FromArgb(255, back);
            string key = font.Name + "|" + font.SizeInPoints.ToString("R", CultureInfo.InvariantCulture) + "|" + font.Style
                    + "|" + ink.ToArgb().ToString("X8", CultureInfo.InvariantCulture) + "|" + ground.ToArgb().ToString("X8", CultureInfo.InvariantCulture);
            int[] box;

            lock (DigitGate)
            {
                if (DigitBoxes.TryGetValue(key, out box))
                {
                    return box;
                }
            }

            Size cell = TextRenderer.MeasureText("0", font, Size.Empty, TextFormatFlags.NoPadding);
            int width = Math.Max(1, cell.Width);
            int height = Math.Max(1, cell.Height);
            int first = -1;
            int last = -1;

            int span = Distance(ink, ground);
            Rectangle area = new Rectangle(0, 0, width, height);

            using (Bitmap bitmap = new Bitmap(width, height))
            {
                using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero))
                using (BufferedGraphicsContext context = new BufferedGraphicsContext())
                using (BufferedGraphics surface = context.Allocate(screen, area))
                using (SolidBrush brush = new SolidBrush(ground))
                using (Graphics canvas = Graphics.FromImage(bitmap))
                {
                    surface.Graphics.FillRectangle(brush, area);
                    TextRenderer.DrawText(surface.Graphics, "0", font, area, ink, LineFlags | TextFormatFlags.Left);
                    canvas.Clear(ground);
                    surface.Render(canvas);
                }

                for (int y = 0; span > 0 && y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        if (Distance(bitmap.GetPixel(x, y), ground) * 4 >= span)
                        {
                            first = first < 0 ? y : first;
                            last = y;
                            break;
                        }
                    }
                }
            }

            box = first < 0 ? new[] { 0, height, height } : new[] { first, last - first + 1, height };

            lock (DigitGate)
            {
                DigitBoxes[key] = box;
            }

            return box;
        }

        private static int RestWidth(Graphics graphics, string text, int start, Font font, int slot)
        {
            int width = 0;
            int from = start;

            while (true)
            {
                int at = RequestFlowPaint.MarkAt(text, from);

                if (at < 0)
                {
                    return width + TextWidth(graphics, text.Substring(from), font);
                }

                width += TextWidth(graphics, text.Substring(from, at - from), font) + slot;
                from = at + 1;
            }
        }

        private static int TextWidth(Graphics graphics, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            string body = text.TrimEnd();
            int spaces = text.Length - body.Length;
            int width = body.Length == 0 ? 0 : TextRenderer.MeasureText(graphics, body, font, Size.Empty, TextFormatFlags.NoPadding).Width;

            if (spaces > 0)
            {
                int pair = TextRenderer.MeasureText(graphics, "00", font, Size.Empty, TextFormatFlags.NoPadding).Width;
                int spaced = TextRenderer.MeasureText(graphics, "0 0", font, Size.Empty, TextFormatFlags.NoPadding).Width;
                width += spaces * (spaced - pair);
            }

            return width;
        }

        private int Px(int logical)
        {
            return (logical * this.dpi) / 96;
        }

        private static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private enum Kind
        {
            Done,
            Fail,
            Running,
            Waiting,
            Over,
            NoResult
        }

        private sealed class State
        {
            internal State(Kind kind, string text, string body, bool hollow, DateTime? end)
            {
                this.Kind = kind;
                this.Text = text;
                this.Body = body;
                this.Hollow = hollow;
                this.End = end;
            }

            internal Kind Kind { get; private set; }

            internal string Text { get; private set; }

            internal string Body { get; private set; }

            internal bool Hollow { get; private set; }

            internal DateTime? End { get; private set; }
        }

        private sealed class Node
        {
            internal Node(int column, int y, string ident, string sub, string when, Kind kind, bool hollow, string tag)
                : this(column, y, ident, sub, when, kind, hollow, tag, new Kind[0], 0)
            {
            }

            internal Node(int column, int y, string ident, string sub, string when, Kind kind, bool hollow, string tag, Kind[] marks, int lastStateStart)
            {
                this.Column = column;
                this.Y = y;
                this.Ident = ident ?? string.Empty;
                this.Sub = sub ?? string.Empty;
                this.When = when ?? string.Empty;
                this.Kind = kind;
                this.Hollow = hollow;
                this.Tag = tag ?? string.Empty;
                this.Marks = marks ?? new Kind[0];
                this.LastStateStart = lastStateStart;
            }

            internal int Column { get; private set; }

            internal int Y { get; private set; }

            internal string Ident { get; private set; }

            internal string Sub { get; private set; }

            internal string When { get; private set; }

            internal Kind Kind { get; private set; }

            internal bool Hollow { get; private set; }

            internal string Tag { get; private set; }

            internal Kind[] Marks { get; private set; }

            internal int LastStateStart { get; private set; }
        }

        private sealed class Link
        {
            internal Link(int fromX, int fromY, int toX, int toY)
            {
                this.FromX = fromX;
                this.FromY = fromY;
                this.ToX = toX;
                this.ToY = toY;
            }

            internal int FromX { get; private set; }

            internal int FromY { get; private set; }

            internal int ToX { get; private set; }

            internal int ToY { get; private set; }
        }

        private sealed class Counts
        {
            internal int Wafers;
            internal int Chips;
            internal int ChipFail;
            internal int ChipNow;
            internal int Lamellas;
            internal int LamellaFail;
            internal int LamellaNow;
            internal int Analyses;
            internal int AnalysisFail;
            internal int AnalysisNow;
        }
    }
}
