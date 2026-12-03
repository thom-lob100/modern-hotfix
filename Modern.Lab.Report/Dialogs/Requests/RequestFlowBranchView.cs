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
        private const int ColumnWidth = 290;
        private const int PillWidth = 262;
        private const int PillHeight = 24;
        private const int RowStep = 31;
        private const int WaferGap = 14;
        private const int HeadHeight = 50;
        private const int Left0 = 8;
        private const int TagWidth = 34;

        private static readonly Font TagFont = ModernFonts.Create(8d, true, FontStyle.Regular);
        private static readonly string[] HeadNames = { "Wafer", "Chip", "Lamella", "Analysis" };
        private static readonly string[] HeadSteps = { "Exchange", "Prep AH", "FIB AH", "TEM AH" };

        private readonly List<Node> nodes = new List<Node>();
        private readonly List<Link> links = new List<Link>();
        private readonly string[] heads = new string[4];
        private int contentHeight;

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
            this.AutoScrollMinSize = new Size(this.Px(Left0 + (ColumnWidth * 3) + PillWidth + 8), this.Px(HeadHeight + this.contentHeight + 8));
            this.AutoScrollPosition = Point.Empty;
            this.Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(this.AutoScrollPosition.X, this.AutoScrollPosition.Y);
            this.DrawHeads(graphics);

            using (Pen pen = new Pen(ModernTheme.Border, Math.Max(1f, this.Px(3) / 2f)))
            {
                foreach (Link link in this.links)
                {
                    int x1 = this.Px(link.FromX);
                    int y1 = this.Px(link.FromY);
                    int x2 = this.Px(link.ToX);
                    int y2 = this.Px(link.ToY);
                    int middle = x1 + ((x2 - x1) / 2);
                    graphics.DrawLines(pen, new[] { new Point(x1, y1), new Point(middle, y1), new Point(middle, y2), new Point(x2, y2) });
                }
            }

            foreach (Node node in this.nodes)
            {
                this.DrawPill(graphics, node);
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

            List<DataRow> leaves = Leaves(all, rounds);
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
                Dictionary<string, DateTime?> waferEnds = new Dictionary<string, DateTime?>(StringComparer.Ordinal);
                List<string> texts = new List<string>();
                Kind waferKind = Kind.Done;

                foreach (string round in rounds)
                {
                    DataRow first = waferRows.Find(delegate (DataRow row) { return string.Equals(entity.RemakeType.Text(row), round, StringComparison.Ordinal); });

                    if (first == null)
                    {
                        continue;
                    }

                    State state = StateOf(first, 0, starts[round], asOf);
                    waferEnds[round] = state.End;
                    texts.Add((string.Equals(round, rounds[0], StringComparison.Ordinal) ? string.Empty : round + " ")
                            + (state.Kind == Kind.Done && state.End.HasValue ? state.End.Value.ToString("MM-dd", CultureInfo.InvariantCulture) : state.Text));
                    waferKind = state.Kind == Kind.Done ? waferKind : state.Kind;
                }

                counts.Wafers += wafer.Length > 0 ? 1 : 0;
                this.nodes.Add(new Node(0, waferY, wafer.Length > 0 ? wafer : "–", "Exchange " + string.Join(" · ", texts.ToArray()), waferKind, string.Empty));

                foreach (string sample in Distinct(waferRows, entity.SampleNm))
                {
                    foreach (string round in rounds)
                    {
                        List<DataRow> chipRows = waferRows.FindAll(delegate (DataRow row)
                        {
                            return string.Equals(entity.SampleNm.Text(row), sample, StringComparison.Ordinal)
                                    && string.Equals(entity.RemakeType.Text(row), round, StringComparison.Ordinal);
                        });

                        if (chipRows.Count == 0)
                        {
                            continue;
                        }

                        this.AddChip(chipRows, ys, waferY, round, rounds[0], sample, waferEnds.ContainsKey(round) ? waferEnds[round] : null, asOf, counts);
                    }
                }
            }

            this.heads[0] = Number(counts.Wafers);
            this.heads[1] = CountText(counts.Chips, counts.ChipFail, counts.ChipNow);
            this.heads[2] = CountText(counts.Lamellas, counts.LamellaFail, counts.LamellaNow);
            this.heads[3] = CountText(counts.Analyses, counts.AnalysisFail, counts.AnalysisNow);
        }

        private void AddChip(List<DataRow> chipRows, Dictionary<DataRow, int> ys, int waferY, string round, string firstRound, string sample, DateTime? waferEnd, DateTime asOf, Counts counts)
        {
            RequestReportEntity entity = Schemas.RequestReport;
            int chipY = (ys[chipRows[0]] + ys[chipRows[chipRows.Count - 1]]) / 2;
            string tag = string.Equals(round, firstRound, StringComparison.Ordinal) ? string.Empty : round;
            this.links.Add(new Link(Left0 + PillWidth, waferY + (PillHeight / 2), Left0 + ColumnWidth, chipY + (PillHeight / 2)));
            State chip = StateOf(chipRows[0], 1, waferEnd, asOf);
            string chipId = entity.ChipWfId.Text(chipRows[0]);
            List<string> subs = new List<string>();

            foreach (DataRow row in chipRows)
            {
                subs.Add(entity.ReqSubSerialNo.Text(row));
            }

            this.nodes.Add(chipId.Length > 0
                    ? new Node(1, chipY, chipId, sample + "  " + chip.Text, chip.Kind, tag)
                    : new Node(1, chipY, sample, string.Join(", ", subs.ToArray()) + "  " + chip.Text, chip.Kind, tag));
            counts.Chips++;
            counts.ChipFail += chip.Kind == Kind.Fail ? 1 : 0;
            counts.ChipNow += IsNow(chip.Kind) ? 1 : 0;

            if (chip.Kind != Kind.Done)
            {
                return;
            }

            foreach (DataRow row in chipRows)
            {
                int rowY = ys[row];
                string sub = entity.ReqSubSerialNo.Text(row);
                this.links.Add(new Link(Left0 + ColumnWidth + PillWidth, chipY + (PillHeight / 2), Left0 + (ColumnWidth * 2), rowY + (PillHeight / 2)));
                State lamella = StateOf(row, 2, chip.End, asOf);
                string lamellaId = entity.LamellaWfId.Text(row);
                this.nodes.Add(new Node(2, rowY, lamellaId.Length > 0 ? lamellaId : sub, (lamellaId.Length > 0 ? sub + "  " : string.Empty) + lamella.Text, lamella.Kind, string.Empty));
                counts.Lamellas++;
                counts.LamellaFail += lamella.Kind == Kind.Fail ? 1 : 0;
                counts.LamellaNow += IsNow(lamella.Kind) ? 1 : 0;

                if (lamella.Kind != Kind.Done)
                {
                    continue;
                }

                this.links.Add(new Link(Left0 + (ColumnWidth * 2) + PillWidth, rowY + (PillHeight / 2), Left0 + (ColumnWidth * 3), rowY + (PillHeight / 2)));
                State analysis = StateOf(row, 3, lamella.End, asOf);
                this.nodes.Add(new Node(3, rowY, sub, analysis.Text, analysis.Kind, string.Empty));
                counts.Analyses++;
                counts.AnalysisFail += analysis.Kind == Kind.Fail ? 1 : 0;
                counts.AnalysisNow += IsNow(analysis.Kind) ? 1 : 0;
            }
        }

        private static List<DataRow> Leaves(List<DataRow> rows, List<string> rounds)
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

                foreach (string sample in Distinct(waferRows, entity.SampleNm))
                {
                    foreach (string round in rounds)
                    {
                        leaves.AddRange(waferRows.FindAll(delegate (DataRow row)
                        {
                            return string.Equals(entity.SampleNm.Text(row), sample, StringComparison.Ordinal)
                                    && string.Equals(entity.RemakeType.Text(row), round, StringComparison.Ordinal);
                        }));
                    }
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

        private static State StateOf(DataRow row, int job, DateTime? previous, DateTime asOf)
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
                    return new State(Kind.Fail, Marked(RequestFlowRows.FailedMark, end), end);
                }

                string result = job == 3 ? "  " + judge.Text(row) : string.Empty;
                return new State(Kind.Done, Marked(RequestFlowRows.PassedMark, end) + result, end);
            }

            if (end.HasValue)
            {
                return new State(Kind.NoResult, RequestFlowRows.NoResultText, end);
            }

            DateTime? scrapped = RequestFlowRows.TimeOf(row, Schemas.RequestReport.ScrapTm);

            if (scrapped.HasValue)
            {
                return new State(Kind.NoResult, "Scrap " + RequestFlowRows.TimeText(scrapped), null);
            }

            DateTime? since = previous.HasValue ? previous : start;
            string mark = start.HasValue ? RequestFlowRows.RunningMark : RequestFlowRows.WaitingMark;

            if (!since.HasValue)
            {
                return new State(start.HasValue ? Kind.Running : Kind.Waiting, mark, null);
            }

            TimeSpan stay = asOf - since.Value;
            Kind kind = stay.TotalHours > RequestFlowRows.OverHours ? Kind.Over : start.HasValue ? Kind.Running : Kind.Waiting;
            return new State(kind, mark + " " + RequestFlowRows.SpanText(stay), null);
        }

        private static string Marked(string mark, DateTime? time)
        {
            return time.HasValue ? mark + " " + RequestFlowRows.TimeText(time) : mark;
        }

        private static bool IsNow(Kind kind)
        {
            return kind == Kind.Running || kind == Kind.Waiting || kind == Kind.Over;
        }

        private static string CountText(int total, int failed, int now)
        {
            string text = Number(total);

            if (failed > 0)
            {
                text += " · " + Number(failed) + " fail";
            }

            if (now > 0)
            {
                text += " · " + Number(now) + " now";
            }

            return text;
        }

        private void DrawHeads(Graphics graphics)
        {
            for (int index = 0; index < HeadNames.Length; index++)
            {
                int x = this.Px(Left0 + (ColumnWidth * index));
                Size nameSize = TextRenderer.MeasureText(graphics, HeadNames[index], ModernFonts.BodyStrong, Size.Empty, TextFormatFlags.NoPadding);
                DrawText(graphics, HeadNames[index], ModernFonts.BodyStrong, ModernTheme.TextPrimary, new Rectangle(x, this.Px(6), nameSize.Width + 2, this.Px(18)));
                DrawText(graphics, HeadSteps[index], ModernFonts.Body, ModernTheme.TextSecondary, new Rectangle(x + nameSize.Width + this.Px(6), this.Px(6), this.Px(120), this.Px(18)));
                DrawText(graphics, this.heads[index] ?? string.Empty, ModernFonts.Body, ModernTheme.TextSecondary, new Rectangle(x, this.Px(26), this.Px(PillWidth), this.Px(18)));
            }
        }

        private void DrawPill(Graphics graphics, Node node)
        {
            Rectangle bounds = new Rectangle(this.Px(Left0 + (ColumnWidth * node.Column)), this.Px(node.Y), this.Px(PillWidth), this.Px(PillHeight));
            Color fill;
            Color edge;
            Color ident;
            Color rest;
            Colors(node.Kind, out fill, out edge, out ident, out rest);

            using (GraphicsPath path = Rounded(bounds, bounds.Height / 2))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(edge, node.Kind == Kind.Done || node.Kind == Kind.NoResult ? 1f : 1.6f))
            {
                if (node.Kind == Kind.Waiting)
                {
                    pen.DashStyle = DashStyle.Dash;
                }

                graphics.FillPath(brush, path);
                graphics.DrawPath(pen, path);
            }

            int padding = this.Px(12);
            int tagWidth = node.Tag.Length > 0 ? this.Px(TagWidth + 6) : 0;
            Size identSize = TextRenderer.MeasureText(graphics, node.Ident, ModernFonts.BodyStrong, Size.Empty, TextFormatFlags.NoPadding);
            int textRight = bounds.Right - padding - tagWidth;
            int identWidth = Math.Min(identSize.Width, Math.Max(0, textRight - bounds.Left - padding));
            DrawText(graphics, node.Ident, ModernFonts.BodyStrong, ident, new Rectangle(bounds.Left + padding, bounds.Top, identWidth, bounds.Height));
            int restLeft = bounds.Left + padding + identWidth + this.Px(8);
            DrawText(graphics, node.Rest, node.Kind == Kind.Done ? ModernFonts.Body : ModernFonts.BodyStrong, rest, new Rectangle(restLeft, bounds.Top, Math.Max(0, textRight - restLeft), bounds.Height));

            if (node.Tag.Length > 0)
            {
                Rectangle tag = new Rectangle(bounds.Right - this.Px(TagWidth + 6), bounds.Top + this.Px(4), this.Px(TagWidth), bounds.Height - this.Px(8));

                using (GraphicsPath path = Rounded(tag, tag.Height / 2))
                using (SolidBrush brush = new SolidBrush(ModernTokenColors.Get("Brush.WarningBackground", ModernTheme.SurfaceAlt)))
                using (Pen pen = new Pen(ModernTokenColors.Get("Brush.WarningText", ModernTheme.Border)))
                {
                    graphics.FillPath(brush, path);
                    graphics.DrawPath(pen, path);
                }

                TextRenderer.DrawText(graphics, node.Tag, TagFont, tag, ModernTokenColors.Get("Brush.WarningText", ModernTheme.TextPrimary),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }

        private static void Colors(Kind kind, out Color fill, out Color edge, out Color ident, out Color rest)
        {
            switch (kind)
            {
                case Kind.Fail:
                    fill = ModernTokenColors.Get("Brush.ErrorBackground", ModernTheme.SurfaceAlt);
                    edge = ModernTokenColors.Get("Brush.ErrorText", ModernTheme.RequiredRed);
                    ident = edge;
                    rest = edge;
                    break;
                case Kind.Running:
                case Kind.Waiting:
                    fill = ModernTokenColors.Get("Brush.InfoBackground", ModernTheme.SurfaceAlt);
                    edge = ModernTheme.Accent;
                    ident = ModernTokenColors.Get("Brush.InfoText", ModernTheme.Accent);
                    rest = ident;
                    break;
                case Kind.Over:
                    fill = ModernTokenColors.Get("Brush.WarningBackground", ModernTheme.SurfaceAlt);
                    edge = ModernTokenColors.Get("Brush.WarningText", ModernTheme.Border);
                    ident = edge;
                    rest = edge;
                    break;
                case Kind.NoResult:
                    fill = ModernTheme.NeutralBackground;
                    edge = ModernTheme.Border;
                    ident = ModernTheme.NeutralText;
                    rest = ModernTheme.NeutralText;
                    break;
                default:
                    fill = ModernTheme.SurfaceAlt;
                    edge = ModernTheme.BorderSubtle;
                    ident = ModernTheme.TextPrimary;
                    rest = ModernTheme.TextSecondary;
                    break;
            }
        }

        private static void DrawText(Graphics graphics, string text, Font font, Color color, Rectangle bounds)
        {
            if (string.IsNullOrEmpty(text) || bounds.Width <= 0)
            {
                return;
            }

            TextRenderer.DrawText(graphics, text, font, bounds, color,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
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

        private int Px(int logical)
        {
            return ScreenDpi.Scale(this, logical);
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
            internal State(Kind kind, string text, DateTime? end)
            {
                this.Kind = kind;
                this.Text = text;
                this.End = end;
            }

            internal Kind Kind { get; private set; }

            internal string Text { get; private set; }

            internal DateTime? End { get; private set; }
        }

        private sealed class Node
        {
            internal Node(int column, int y, string ident, string rest, Kind kind, string tag)
            {
                this.Column = column;
                this.Y = y;
                this.Ident = ident ?? string.Empty;
                this.Rest = rest ?? string.Empty;
                this.Kind = kind;
                this.Tag = tag ?? string.Empty;
            }

            internal int Column { get; private set; }

            internal int Y { get; private set; }

            internal string Ident { get; private set; }

            internal string Rest { get; private set; }

            internal Kind Kind { get; private set; }

            internal string Tag { get; private set; }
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
