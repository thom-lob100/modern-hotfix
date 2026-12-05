using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using Modern.Lab.Theming;

namespace Modern.Lab.Controls.Wpf.Data
{
    /// <summary>
    /// 목록 모양(<see cref="GridLook.List"/>)의 묶음 띠 한 줄(2026-12-04) — 직접 그린다. 왼쪽부터 이름 · 칩 · 한 줄 설명이 일정한 틈으로 놓이고,
    /// <see cref="GridRowBand.Spacer"/> 뒤의 내용(상태 네모 · 칩 · 글자)은 적은 순서 그대로 띠의 오른쪽 끝에 맞춰 놓인다 — 맨 끝이 글자면
    /// 그 글자는 최소 폭 안에서 오른쪽 맞춤이다. 설명은 이어 적은 글자 조각들을 한 줄로 잇는다(틈 없이 — 띄어쓰기는 글자에 든 그대로).
    /// 폭이 모자라면 이름과 칩을 먼저 지킨다 — 오른쪽의 상태 네모는 남은 폭에 드는 만큼만 그리고 못 그린 수를 <c>+n</c> 으로 적으며,
    /// 설명은 그 사이 남은 폭에서 잘린다. 그래도 넘치면 오른쪽 묶음을 앞 조각부터 빼고, 마지막 글자는 남은 폭에서 줄임표로 줄이거나
    /// 뺀다 — 오른쪽 묶음을 이름 · 칩 위에 겹쳐 그리지 않는다. 글자 · 칩 · 네모의 세로 자리는 정수 픽셀이다(<see cref="GridInk"/>). 색 · 글자 크기 · 높이는
    /// 목록 토큰이다. 띠의 위쪽 선은 그리지 않는다 — 앞 줄 아래(또는 머리글 아래)의 두꺼운 선이 그 자리다(병합 오버레이 · 머리글이 그린다).
    /// 그린 글자는 화면 낭독기에 한 줄 글자로 노출한다.
    /// </summary>
    internal sealed class GridBandStripElement : FrameworkElement
    {
        private const double SidePadding = 8d;
        private const double ItemGap = 14d;
        private const double TitleMinWidth = 112d;
        private const double ChipPaddingX = 8d;
        private const double ChipPaddingY = 2d;
        private const double ChipRadius = 10d;
        private const double MarkWidth = 16d;
        private const double MarkHeight = 14d;
        private const double MarkGap = 2d;
        private const double MarkRadius = 3d;
        private const double MarkBorder = 1.5d;
        private const double MoreGap = 4d;
        private const double TrailingMinWidth = 96d;
        private const double TrailingClipMinWidth = 24d;
        private const double BottomLine = 1d;

        private const string TitleSize = "Font.Size.ListTitle";
        private const string TextSize = "Font.Size.List";
        private const string ChipSize = "Font.Size.ListTag";

        // 숫자 폭 — 글꼴 · 크기 · 굵기 · 배율이 같으면 같다. 띠마다 · 칩마다 다시 재지 않게 한 번 잰 값을 함께 쓴다(0~9 의 폭과 그 최댓값).
        private static readonly Dictionary<string, double[]> DigitWidths = new Dictionary<string, double[]>(StringComparer.Ordinal);

        // 숫자 폭 사전의 자물쇠 — 화면마다 UI 스레드가 다를 수 있어(창마다 제 스레드) 읽기 · 쓰기를 잠근다. 재는 일은 잠그지 않는다.
        private static readonly object DigitGate = new object();

        private readonly GridRowBand band;

        // 이 띠의 칩 폭 — 글자마다 한 번 세어 자리 잡기와 그리기에 함께 쓴다. 숫자 폭의 열쇠가 바뀌면(글꼴 · 배율) 비운다.
        private readonly Dictionary<string, double> chipWidths = new Dictionary<string, double>(StringComparer.Ordinal);
        private string chipWidthKey = string.Empty;

        internal GridBandStripElement(GridRowBand band, double height)
        {
            this.band = band;
            this.Height = height;
            this.ClipToBounds = true;
            this.SnapsToDevicePixels = true;
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new GridInkPeer(this, this.SpokenText);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? 0d : availableSize.Width;
            return new Size(width, double.IsNaN(this.Height) ? 0d : this.Height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            double width = this.RenderSize.Width;
            double height = this.RenderSize.Height;
            double area = height - BottomLine;

            drawingContext.DrawRectangle(
                    GridInk.Brush(this, this.band.Dimmed ? "Brush.List.BandDoneBackground" : "Brush.List.BandBackground"),
                    null, new Rect(0d, 0d, width, area));
            drawingContext.DrawRectangle(GridInk.Brush(this, "Brush.List.BandBottomLine"), null, new Rect(0d, area, width, BottomLine));

            List<GridRowBand.Part> leading = new List<GridRowBand.Part>();
            List<GridRowBand.Part> trailing = new List<GridRowBand.Part>();
            List<GridRowBand.Part> target = leading;

            foreach (GridRowBand.Part part in this.band.Parts)
            {
                if (part.Kind == GridRowBand.PartKind.Spacer)
                {
                    target = trailing;
                    continue;
                }

                target.Add(part);
            }

            // 이름과 칩이 먼저다 — 오른쪽 묶음은 그 뒤에 남은 폭까지만 차지한다.
            double keep = this.KeptWidth(leading);
            List<Item> items = this.TrailingItems(trailing);
            double right = width - SidePadding;
            double room = keep > SidePadding ? right - keep - ItemGap : right - SidePadding;
            this.Fit(items, Math.Max(0d, room));
            double trailingLeft = this.DrawItems(drawingContext, items, right, area);

            drawingContext.PushClip(new RectangleGeometry(new Rect(0d, 0d, Math.Max(0d, Math.Max(keep, trailingLeft - ItemGap)), area)));
            this.DrawLeading(drawingContext, leading, SidePadding, area);
            drawingContext.Pop();
        }

        // 왼쪽에서 늘 지키는 폭 — 맨 앞에 이어 적은 이름과 칩이 놓이는 오른쪽 끝. 그 뒤의 설명 글자는 세지 않는다(남은 폭에서 잘린다).
        private double KeptWidth(List<GridRowBand.Part> parts)
        {
            double cursor = SidePadding;
            bool first = true;

            foreach (GridRowBand.Part part in parts)
            {
                if (part.Text.Length == 0)
                {
                    continue;
                }

                if (part.Kind == GridRowBand.PartKind.Title)
                {
                    cursor += (first ? 0d : ItemGap)
                            + Math.Max(TitleMinWidth, Math.Ceiling(GridInk.Text(this, part.Text, TitleSize, GridInk.Heavy, null).WidthIncludingTrailingWhitespace));
                    first = false;
                }
                else if (part.Kind == GridRowBand.PartKind.Tag)
                {
                    cursor += (first ? 0d : ItemGap) + this.ChipWidth(part.Text);
                    first = false;
                }
                else
                {
                    break;
                }
            }

            return cursor;
        }

        // 오른쪽 묶음의 조각 — 이어 적은 글자는 한 덩어리, 칩과 상태 네모 줄은 하나씩. 적은 순서 그대로다.
        private List<Item> TrailingItems(List<GridRowBand.Part> parts)
        {
            List<Item> items = new List<Item>();
            Item text = null;

            foreach (GridRowBand.Part part in parts)
            {
                if (part.Kind == GridRowBand.PartKind.Marks || part.Kind == GridRowBand.PartKind.Steps)
                {
                    GridBandMark[] marks = MarksOf(part);

                    if (marks.Length > 0)
                    {
                        Item item = new Item();
                        item.Marks = marks;
                        item.Shown = marks.Length;
                        item.Width = MarksWidth(marks.Length);
                        items.Add(item);
                    }

                    text = null;
                    continue;
                }

                if (part.Text.Length == 0)
                {
                    continue;
                }

                if (part.Kind == GridRowBand.PartKind.Tag)
                {
                    Item chip = new Item();
                    chip.Chip = part;
                    chip.Width = this.ChipWidth(part.Text);
                    items.Add(chip);
                    text = null;
                    continue;
                }

                if (text == null)
                {
                    text = new Item();
                    text.Runs = new List<FormattedText>();
                    items.Add(text);
                }

                FormattedText run = GridInk.Text(
                        this, part.Text, part.Kind == GridRowBand.PartKind.Title ? TitleSize : TextSize,
                        part.Kind == GridRowBand.PartKind.Title ? GridInk.Heavy
                                : part.Kind == GridRowBand.PartKind.Strong || part.Semantic != SemanticKind.None ? GridInk.Strong
                                : GridInk.Body,
                        GridInk.Brush(this, part.Semantic == SemanticKind.None ? "Brush.List.BandNote" : TextKey(part.Semantic)));
                text.Runs.Add(run);
                text.Width += run.WidthIncludingTrailingWhitespace;
            }

            // 맨 끝이 글자면 최소 폭 안에서 오른쪽 맞춤이다.
            if (items.Count > 0 && items[items.Count - 1].Runs != null)
            {
                Item last = items[items.Count - 1];
                last.TextWidth = last.Width;
                last.Width = Math.Max(TrailingMinWidth, Math.Ceiling(last.Width));
            }

            return items;
        }

        // 오른쪽 묶음을 남은 폭에 맞춘다 — 넘치면 상태 네모를 앞 줄부터 드는 만큼만 남기고 못 그린 수를 +n 으로 적는다. 그래도 넘치면
        // 끝 글자의 오른쪽 맞춤 자리(최소 폭)를 내주고 앞 조각부터 뺀다. 마지막 조각 하나도 들지 않으면 글자는 남은 폭에서 줄임표로
        // 줄이고(그 자리도 없으면 뺀다) 칩 · 네모 줄은 뺀다 — 이름 · 칩 위에 겹쳐 그리지 않는다(2026-12-04, 코덱스 3562e11d 검토).
        private void Fit(List<Item> items, double room)
        {
            this.FitMarks(items, room);

            if (Total(items) <= room)
            {
                return;
            }

            Item last = items.Count > 0 ? items[items.Count - 1] : null;

            if (last != null && last.Runs != null && last.TextWidth > 0d)
            {
                last.Width = Math.Ceiling(last.TextWidth);

                // 내준 자리만큼 네모를 다시 맞춘다.
                foreach (Item item in items)
                {
                    if (item.Marks != null)
                    {
                        item.Shown = item.Marks.Length;
                        item.More = null;
                        item.Width = MarksWidth(item.Marks.Length);
                    }
                }

                this.FitMarks(items, room);

                if (Total(items) <= room)
                {
                    return;
                }
            }

            while (items.Count > 1 && Total(items) > room)
            {
                items.RemoveAt(0);
            }

            if (items.Count == 1 && items[0].Width > room)
            {
                Item only = items[0];

                if (only.Runs != null && room >= TrailingClipMinWidth)
                {
                    only.Clip = room;
                    only.Width = room;
                    only.TextWidth = 0d;
                }
                else
                {
                    items.Clear();
                }
            }
        }

        private void FitMarks(List<Item> items, double room)
        {
            foreach (Item item in items)
            {
                if (item.Marks == null)
                {
                    continue;
                }

                double total = Total(items);

                if (total <= room)
                {
                    return;
                }

                double others = total - item.Width;
                string widest = "+" + item.Marks.Length.ToString(CultureInfo.InvariantCulture);
                double moreWidth = Math.Ceiling(GridInk.Text(this, widest, TextSize, GridInk.Body, null).WidthIncludingTrailingWhitespace);
                double left = room - others - moreWidth - MoreGap;
                int shown = Math.Max(0, Math.Min(item.Marks.Length - 1, (int)Math.Floor((left + MarkGap) / (MarkWidth + MarkGap))));
                item.Shown = shown;
                item.More = "+" + (item.Marks.Length - shown).ToString(CultureInfo.InvariantCulture);
                item.Width = (shown > 0 ? MarksWidth(shown) + MoreGap : 0d) + moreWidth;
            }
        }

        private static double Total(List<Item> items)
        {
            double total = 0d;

            for (int index = 0; index < items.Count; index++)
            {
                total += items[index].Width + (index > 0 ? ItemGap : 0d);
            }

            return total;
        }

        // 오른쪽 묶음을 오른쪽 끝에 맞춰 순서대로 그린다. 묶음의 왼쪽 끝을 돌려준다(없으면 오른쪽 끝).
        private double DrawItems(DrawingContext drawingContext, List<Item> items, double right, double area)
        {
            if (items.Count == 0)
            {
                return right;
            }

            double left = right - Total(items);
            double cursor = left;

            foreach (Item item in items)
            {
                if (item.Marks != null)
                {
                    GridBandMark[] shown = new GridBandMark[item.Shown];
                    Array.Copy(item.Marks, shown, item.Shown);
                    this.DrawMarks(drawingContext, shown, cursor, area);

                    if (item.More != null)
                    {
                        FormattedText more = GridInk.Text(this, item.More, TextSize, GridInk.Body, GridInk.Brush(this, "Brush.List.BandNote"));
                        GridInk.Draw(
                                drawingContext, more, cursor + (item.Shown > 0 ? MarksWidth(item.Shown) + MoreGap : 0d),
                                GridInk.CenteredBaseline(this, TextSize, area));
                    }
                }
                else if (item.Chip != null)
                {
                    this.DrawChip(drawingContext, item.Chip, cursor, area);
                }
                else
                {
                    // 글자 덩어리 — 최소 폭으로 넓어진 끝 덩어리는 그 안에서 오른쪽에 붙는다.
                    double runLeft = item.TextWidth > 0d ? cursor + item.Width - item.TextWidth : cursor;
                    double runRoom = item.Clip > 0d ? item.Clip : double.PositiveInfinity;

                    if (item.Clip > 0d)
                    {
                        drawingContext.PushClip(new RectangleGeometry(new Rect(cursor, 0d, item.Clip, area)));
                    }

                    foreach (FormattedText run in item.Runs)
                    {
                        if (run.WidthIncludingTrailingWhitespace > runRoom)
                        {
                            // 남은 폭을 넘는 조각 — 줄임표로 줄여 그리고 뒤 조각은 그리지 않는다.
                            if (runRoom >= 1d)
                            {
                                run.MaxTextWidth = runRoom;
                                run.MaxLineCount = 1;
                                run.Trimming = TextTrimming.CharacterEllipsis;
                                GridInk.Draw(drawingContext, run, runLeft, GridInk.CenteredBaseline(this, TextSize, area));
                            }

                            break;
                        }

                        GridInk.Draw(drawingContext, run, runLeft, GridInk.CenteredBaseline(this, TextSize, area));
                        runLeft += run.WidthIncludingTrailingWhitespace;
                        runRoom -= run.WidthIncludingTrailingWhitespace;
                    }

                    if (item.Clip > 0d)
                    {
                        drawingContext.Pop();
                    }
                }

                cursor += item.Width + ItemGap;
            }

            return left;
        }

        private void DrawLeading(DrawingContext drawingContext, List<GridRowBand.Part> parts, double left, double area)
        {
            double cursor = left;
            bool first = true;
            bool inStatement = false;

            foreach (GridRowBand.Part part in parts)
            {
                bool statement = IsStatement(part.Kind);

                if (part.Kind != GridRowBand.PartKind.Marks && part.Kind != GridRowBand.PartKind.Steps && part.Text.Length == 0)
                {
                    continue;
                }

                // 이어 적은 글자 조각은 틈 없이 잇는다 — 조각 묶음의 앞에만 틈을 둔다.
                if (!first && !(statement && inStatement))
                {
                    cursor += ItemGap;
                }

                first = false;
                inStatement = statement;

                switch (part.Kind)
                {
                    case GridRowBand.PartKind.Title:
                        FormattedText title = GridInk.Text(
                                this, part.Text, TitleSize, GridInk.Heavy,
                                GridInk.Brush(this, this.band.Dimmed ? "Brush.List.BandDoneText" : "Brush.List.Text"));
                        GridInk.Draw(drawingContext, title, cursor, GridInk.CenteredBaseline(this, TitleSize, area));
                        cursor += Math.Max(TitleMinWidth, Math.Ceiling(title.WidthIncludingTrailingWhitespace));
                        break;
                    case GridRowBand.PartKind.Tag:
                        cursor += this.DrawChip(drawingContext, part, cursor, area);
                        break;
                    case GridRowBand.PartKind.Marks:
                    case GridRowBand.PartKind.Steps:
                        GridBandMark[] marks = MarksOf(part);
                        this.DrawMarks(drawingContext, marks, cursor, area);
                        cursor += MarksWidth(marks.Length);
                        break;
                    default:
                        FormattedText run = GridInk.Text(
                                this, part.Text, TextSize,
                                part.Kind == GridRowBand.PartKind.Strong || part.Semantic != SemanticKind.None ? GridInk.Strong : GridInk.Body,
                                GridInk.Brush(this, TextKey(part.Semantic)));
                        GridInk.Draw(drawingContext, run, cursor, GridInk.CenteredBaseline(this, TextSize, area));
                        cursor += run.WidthIncludingTrailingWhitespace;
                        break;
                }
            }
        }

        // 칩의 폭 — 숫자는 모두 가장 넓은 숫자의 폭으로 센다(2026-12-05). 숫자마다 폭이 다른 글꼴이라 자릿수가 같은 번호 칩도 폭이
        // 들쭉날쭉했다. 글자는 그 폭의 가운데에 놓는다.
        private double ChipWidth(string text)
        {
            string value = text ?? string.Empty;
            string key;
            double[] digits = this.Digits(out key);

            if (!string.Equals(key, this.chipWidthKey, StringComparison.Ordinal))
            {
                this.chipWidths.Clear();
                this.chipWidthKey = key;
            }

            double width;

            if (!this.chipWidths.TryGetValue(value, out width))
            {
                width = Math.Ceiling(this.ChipTextWidth(value, digits) + (2d * ChipPaddingX));
                this.chipWidths[value] = width;
            }

            return width;
        }

        private double ChipTextWidth(string value, double[] digits)
        {
            double width = GridInk.Text(this, value, ChipSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace;
            int count = 0;
            double own = 0d;

            foreach (char letter in value)
            {
                if (letter >= '0' && letter <= '9')
                {
                    count++;
                    own += digits[letter - '0'];
                }
            }

            return count == 0 ? width : width - own + (count * digits[10]);
        }

        // 0~9 의 폭과 그 최댓값(열한 번째) — 글꼴 · 크기 · 굵기 · 배율 · 화면 언어(글자를 잴 때 쓰는 문화권)로 만든 열쇠마다 한 번만 잰다.
        private double[] Digits(out string key)
        {
            object weight = this.TryFindResource(GridInk.Strong);
            key = System.Windows.Documents.TextElement.GetFontFamily(this).Source
                    + "|" + GridInk.Size(this, ChipSize).ToString("R", CultureInfo.InvariantCulture)
                    + "|" + (weight == null ? string.Empty : weight.ToString())
                    + "|" + VisualTreeHelper.GetDpi(this).PixelsPerDip.ToString("R", CultureInfo.InvariantCulture)
                    + "|" + TextOptions.GetTextFormattingMode(this)
                    + "|" + CultureInfo.CurrentUICulture.Name;
            double[] widths;

            lock (DigitGate)
            {
                if (DigitWidths.TryGetValue(key, out widths))
                {
                    return widths;
                }
            }

            widths = new double[11];

            for (int digit = 0; digit <= 9; digit++)
            {
                widths[digit] = GridInk.Text(
                        this, digit.ToString(CultureInfo.InvariantCulture), ChipSize, GridInk.Strong, null).WidthIncludingTrailingWhitespace;
                widths[10] = Math.Max(widths[10], widths[digit]);
            }

            lock (DigitGate)
            {
                DigitWidths[key] = widths;
            }

            return widths;
        }

        private static double MarksWidth(int count)
        {
            return count <= 0 ? 0d : (count * MarkWidth) + ((count - 1) * MarkGap);
        }

        // 칩 — 글자 줄 위아래로 2, 좌우 8, 둥근 모서리. 그린 폭을 돌려준다.
        private double DrawChip(DrawingContext drawingContext, GridRowBand.Part part, double left, double area)
        {
            string background;
            string foreground;

            switch (part.Semantic)
            {
                case SemanticKind.Warning:
                    background = "Brush.Tone.AddedBackground";
                    foreground = "Brush.Tone.AddedText";
                    break;
                case SemanticKind.Success:
                    background = "Brush.Tone.DoneChipBackground";
                    foreground = "Brush.Tone.DoneChipText";
                    break;
                case SemanticKind.Error:
                    background = "Brush.Tone.FailBackground";
                    foreground = "Brush.Tone.FailText";
                    break;
                case SemanticKind.Info:
                    background = "Brush.Tone.RunBackground";
                    foreground = "Brush.Tone.RunText";
                    break;
                default:
                    background = "Brush.Tone.ChipBackground";
                    foreground = "Brush.Tone.ChipText";
                    break;
            }

            FormattedText text = GridInk.Text(this, part.Text, ChipSize, GridInk.Strong, GridInk.Brush(this, foreground));
            double boxHeight = GridInk.Line(this, ChipSize) + (2d * ChipPaddingY);
            double top = Math.Floor((area - boxHeight) / 2d);
            double width = this.ChipWidth(part.Text);

            double inner = width - (2d * ChipPaddingX);
            double textLeft = left + ChipPaddingX + Math.Floor(Math.Max(0d, inner - text.WidthIncludingTrailingWhitespace) / 2d);

            drawingContext.DrawRoundedRectangle(GridInk.Brush(this, background), null, new Rect(left, top, width, boxHeight), ChipRadius, ChipRadius);
            GridInk.Draw(drawingContext, text, textLeft, top + ChipPaddingY + GridInk.Ascent(this, ChipSize));
            return width;
        }

        private void DrawMarks(DrawingContext drawingContext, GridBandMark[] marks, double left, double area)
        {
            double top = Math.Floor((area - MarkHeight) / 2d);
            double cursor = left;

            foreach (GridBandMark mark in marks)
            {
                Rect box = new Rect(cursor, top, MarkWidth, MarkHeight);

                if (mark == GridBandMark.NotStarted)
                {
                    // 빈 네모 — 테두리를 네모 안쪽에 그린다(바깥 크기는 다른 네모와 같다).
                    Pen pen = new Pen(GridInk.Brush(this, "Brush.Tone.SquarePlanBorder"), MarkBorder);
                    pen.Freeze();
                    Rect inner = new Rect(
                            box.X + (MarkBorder / 2d), box.Y + (MarkBorder / 2d),
                            box.Width - MarkBorder, box.Height - MarkBorder);
                    drawingContext.DrawRoundedRectangle(
                            GridInk.Brush(this, "Brush.Tone.SquarePlan"), pen, inner,
                            MarkRadius - (MarkBorder / 2d), MarkRadius - (MarkBorder / 2d));
                }
                else
                {
                    drawingContext.DrawRoundedRectangle(GridInk.Brush(this, MarkKey(mark)), null, box, MarkRadius, MarkRadius);
                }

                cursor += MarkWidth + MarkGap;
            }
        }

        // 화면 낭독기가 읽을 글자 — 그린 글자를 적은 순서대로 잇는다(상태 네모는 글자가 없다). 이어 적은 설명 조각은 그대로 잇고,
        // 오른쪽 맞춤 자리(Spacer)나 상태 네모를 지난 다음 글자는 띄운다 — 화면에서 떨어져 있는 왼쪽 설명과 오른쪽 상태가 한 낱말로
        // 붙어 읽혔다(2026-12-04, 코덱스 3562e11d 검토).
        private string SpokenText()
        {
            StringBuilder text = new StringBuilder();
            GridRowBand.PartKind previous = GridRowBand.PartKind.Spacer;
            bool apart = false;

            foreach (GridRowBand.Part part in this.band.Parts)
            {
                if (part.Kind == GridRowBand.PartKind.Spacer || part.Kind == GridRowBand.PartKind.Marks || part.Kind == GridRowBand.PartKind.Steps)
                {
                    apart = true;
                    continue;
                }

                if (part.Text.Length == 0)
                {
                    continue;
                }

                bool joins = text.Length > 0 && !apart && IsStatement(part.Kind) && IsStatement(previous);
                apart = false;

                if (text.Length > 0 && !joins)
                {
                    text.Append(' ');
                }

                text.Append(part.Text);
                previous = part.Kind;
            }

            return text.ToString();
        }

        private static bool IsStatement(GridRowBand.PartKind kind)
        {
            return kind == GridRowBand.PartKind.Text || kind == GridRowBand.PartKind.Strong || kind == GridRowBand.PartKind.Note;
        }

        private static GridBandMark[] MarksOf(GridRowBand.Part part)
        {
            if (part.Kind == GridRowBand.PartKind.Marks)
            {
                return part.Marks;
            }

            GridBandMark[] marks = new GridBandMark[part.States.Length];

            for (int index = 0; index < marks.Length; index++)
            {
                marks[index] = GridRowBand.MarkOf(part.States[index]);
            }

            return marks;
        }

        private static string MarkKey(GridBandMark mark)
        {
            switch (mark)
            {
                case GridBandMark.Scrapped:
                    return "Brush.Tone.SquareScrap";
                case GridBandMark.Done:
                    return "Brush.Tone.SquareDone";
                case GridBandMark.Failed:
                    return "Brush.Tone.SquareFail";
                case GridBandMark.Running:
                    return "Brush.Tone.SquareRun";
                case GridBandMark.Waiting:
                    return "Brush.Tone.SquareWait";
                case GridBandMark.Over:
                    return "Brush.Tone.SquareOver";
                case GridBandMark.NoResult:
                    return "Brush.Tone.SquareNone";
                default:
                    return "Brush.Tone.SquarePlan";
            }
        }

        private static string TextKey(SemanticKind kind)
        {
            switch (kind)
            {
                case SemanticKind.Error:
                    return "Brush.Tone.Red";
                case SemanticKind.Info:
                    return "Brush.Tone.Now";
                case SemanticKind.Warning:
                    return "Brush.Tone.Over";
                default:
                    return "Brush.List.BandText";
            }
        }

        // 오른쪽 묶음의 조각 하나 — 글자 덩어리(Runs) · 칩(Chip) · 상태 네모 줄(Marks) 가운데 하나다.
        private sealed class Item
        {
            internal List<FormattedText> Runs { get; set; }

            internal GridRowBand.Part Chip { get; set; }

            internal GridBandMark[] Marks { get; set; }

            // 글자 덩어리가 남은 폭에 들지 않아 줄여 그릴 때의 폭(0 = 줄이지 않는다).
            internal double Clip { get; set; }

            internal int Shown { get; set; }

            internal string More { get; set; }

            internal double Width { get; set; }

            internal double TextWidth { get; set; }
        }
    }
}
