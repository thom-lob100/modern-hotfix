using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Modern.Lab.Theming;
using Modern.Lab.WinForms.Rendering;

namespace Modern.Lab.Report
{
    internal static class RequestFlowPaint
    {
        internal static readonly Font Text13 = ModernFonts.Create(13d, false, FontStyle.Regular);
        internal static readonly Font Strong13 = ModernFonts.Create(13d, true, FontStyle.Regular);
        internal static readonly Font Text12 = ModernFonts.Create(12d, false, FontStyle.Regular);
        internal static readonly Font Text125 = ModernFonts.Create(12.5d, false, FontStyle.Regular);
        internal static readonly Font Strong125 = ModernFonts.Create(12.5d, true, FontStyle.Regular);
        internal static readonly Font Heavy125 = ModernFonts.Create(12.5d, false, FontStyle.Bold);
        internal static readonly Font Text11 = ModernFonts.Create(11d, false, FontStyle.Regular);
        internal static readonly Font Heavy22 = ModernFonts.Create(22d, false, FontStyle.Bold);
        internal static readonly Font Heavy13 = ModernFonts.Create(13d, false, FontStyle.Bold);

        internal const string MarkSlot = "O";
        private const float CapRatio = 0.7f;
        private const double MarkRatio = 0.64d;
        private const float MarkStroke = 1.5f;

        private static readonly StringFormat Typographic = CreateFormat(false);
        private static readonly StringFormat Trimmed = CreateFormat(true);

        internal static Color Token(string key)
        {
            return ModernTokenColors.Get(key, ModernTheme.TextPrimary);
        }

        internal static float Width(Graphics graphics, string text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            int lead = Lead(text);
            float width = lead > 0 ? graphics.MeasureString(new string(' ', lead), font, int.MaxValue, Typographic).Width : 0f;
            return lead < text.Length ? width + graphics.MeasureString(text.Substring(lead), font, int.MaxValue, Typographic).Width : width;
        }

        private static int Lead(string text)
        {
            int lead = 0;

            while (lead < text.Length && text[lead] == ' ')
            {
                lead++;
            }

            return lead;
        }

        internal static int Ascent(Graphics graphics, Font font)
        {
            FontFamily family = font.FontFamily;
            return (int)Math.Round(font.GetHeight(graphics) * family.GetCellAscent(font.Style) / family.GetLineSpacing(font.Style));
        }

        internal static float Left(Graphics graphics, string text, Font font, Color color, float left, int baseline)
        {
            if (string.IsNullOrEmpty(text))
            {
                return left;
            }

            int lead = Lead(text);
            float start = lead > 0 ? left + graphics.MeasureString(new string(' ', lead), font, int.MaxValue, Typographic).Width : left;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;

            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.DrawString(text.Substring(lead), font, brush, start, baseline - Ascent(graphics, font), Typographic);
            }

            return left + Width(graphics, text, font);
        }

        internal static void Right(Graphics graphics, string text, Font font, Color color, float right, int baseline)
        {
            Left(graphics, text, font, color, right - Width(graphics, text, font), baseline);
        }

        internal static void Clipped(Graphics graphics, string text, Font font, Color color, float left, int baseline, float width)
        {
            if (string.IsNullOrEmpty(text) || width <= 0f)
            {
                return;
            }

            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            RectangleF bounds = new RectangleF(left, baseline - Ascent(graphics, font), width, font.GetHeight(graphics) + 1f);

            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.DrawString(text, font, brush, bounds, Trimmed);
            }
        }

        private static StringFormat CreateFormat(bool trimmed)
        {
            StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.FormatFlags = format.FormatFlags | StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            format.Trimming = trimmed ? StringTrimming.EllipsisCharacter : StringTrimming.None;
            return format;
        }

        internal static GraphicsPath Rounded(RectangleF bounds, float radius)
        {
            float diameter = Math.Max(0.5f, Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height)));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        internal static void Fill(Graphics graphics, Color color, RectangleF bounds, float radius)
        {
            using (GraphicsPath path = Rounded(bounds, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillPath(brush, path);
            }
        }

        internal static float Pill(
                Graphics graphics, string text, string backgroundKey, string foregroundKey, string markKey,
                float left, int height, int paddingX, int baseline)
        {
            float width = MarkedWidth(graphics, text, Text13) + (paddingX * 2);
            float cap = Cap(EmPixels(graphics, Text13));
            float top = baseline - cap - (float)Math.Floor((height - cap) / 2f);
            Fill(graphics, Token(backgroundKey), new RectangleF(left, top, width, height), height / 2f);
            MarkedLeft(graphics, text, Text13, Token(foregroundKey), Token(markKey), left + paddingX, baseline);
            return left + width;
        }

        internal static float Cap(float emPixels)
        {
            return (float)Math.Round(emPixels * CapRatio);
        }

        internal static bool IsMark(char letter)
        {
            return letter == RequestFlowRows.RunningMark[0] || letter == RequestFlowRows.WaitingMark[0];
        }

        internal static int MarkAt(string text, int start)
        {
            for (int index = Math.Max(0, start); index < (text ?? string.Empty).Length; index++)
            {
                if (IsMark(text[index]))
                {
                    return index;
                }
            }

            return -1;
        }

        internal static float EmPixels(Graphics graphics, Font font)
        {
            FontFamily family = font.FontFamily;
            return font.GetHeight(graphics) * family.GetEmHeight(font.Style) / family.GetLineSpacing(font.Style);
        }

        internal static float MarkedWidth(Graphics graphics, string text, Font font)
        {
            string value = text ?? string.Empty;
            float width = 0f;
            int start = 0;

            for (int index = 0; index < value.Length; index++)
            {
                if (!IsMark(value[index]))
                {
                    continue;
                }

                width += Width(graphics, value.Substring(start, index - start), font) + Width(graphics, MarkSlot, font);
                start = index + 1;
            }

            return width + Width(graphics, value.Substring(start), font);
        }

        internal static float MarkedLeft(Graphics graphics, string text, Font font, Color color, Color markColor, float left, int baseline)
        {
            string value = text ?? string.Empty;
            float x = left;
            int start = 0;

            for (int index = 0; index < value.Length; index++)
            {
                if (!IsMark(value[index]))
                {
                    continue;
                }

                x = Left(graphics, value.Substring(start, index - start), font, color, x, baseline);
                float slot = Width(graphics, MarkSlot, font);
                Mark(graphics, value[index], markColor, x, slot, baseline, EmPixels(graphics, font));
                x += slot;
                start = index + 1;
            }

            return Left(graphics, value.Substring(start), font, color, x, baseline);
        }

        internal static void Mark(Graphics graphics, char mark, Color color, float left, float slot, float baseline, float emPixels)
        {
            float cap = Cap(emPixels);
            Circle(graphics, mark, color, left, slot, baseline - cap, cap, (float)Math.Round(emPixels * MarkRatio));
        }

        internal static void MarkIn(Graphics graphics, char mark, Color color, float left, float slot, float digitTop, float digitHeight)
        {
            Circle(graphics, mark, color, left, slot, digitTop, digitHeight, (float)Math.Round(digitHeight * MarkRatio / CapRatio));
        }

        private static void Circle(Graphics graphics, char mark, Color color, float left, float slot, float digitTop, float digitHeight, float wanted)
        {
            float diameter = wanted;

            if (((int)(digitHeight - diameter)) % 2 != 0)
            {
                diameter -= 1f;
            }

            float x = (float)Math.Round(left + ((slot - diameter) / 2f));
            float y = digitTop + ((digitHeight - diameter) / 2f);
            float stroke = MarkStroke * graphics.DpiX / 96f;
            SmoothingMode smoothing = graphics.SmoothingMode;
            PixelOffsetMode offset = graphics.PixelOffsetMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;

            if (mark == RequestFlowRows.RunningMark[0])
            {
                using (SolidBrush brush = new SolidBrush(color))
                {
                    graphics.FillEllipse(brush, x, y, diameter, diameter);
                }
            }
            else
            {
                using (Pen pen = new Pen(color, stroke))
                {
                    graphics.DrawEllipse(pen, x + (stroke / 2f), y + (stroke / 2f), diameter - stroke, diameter - stroke);
                }
            }

            graphics.SmoothingMode = smoothing;
            graphics.PixelOffsetMode = offset;
        }
    }
}
