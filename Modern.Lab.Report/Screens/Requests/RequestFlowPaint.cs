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

        internal static float Pill(Graphics graphics, string text, string backgroundKey, string foregroundKey, float left, int top, int height, int paddingX, int baseline)
        {
            float width = Width(graphics, text, Strong125) + (paddingX * 2);
            Fill(graphics, Token(backgroundKey), new RectangleF(left, top, width, height), height / 2f);
            Left(graphics, text, Strong125, Token(foregroundKey), left + paddingX, baseline);
            return left + width;
        }
    }
}
