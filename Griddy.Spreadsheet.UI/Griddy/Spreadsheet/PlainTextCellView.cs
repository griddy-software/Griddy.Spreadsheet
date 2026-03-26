using System.Drawing;
using System.Drawing.Text;
using Griddy.Forms;
using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet;

/// <summary>
/// Default cell view for value types without a dedicated renderer. Matches worksheet plain-text painting: font
/// (including conditional format font override), horizontal/vertical alignment, zoom, and <see cref="TextRenderingHint"/>.
/// </summary>
public sealed class PlainTextCellView : CellView
{
    public PlainTextCellView(IRange? range) : base(range!)
    {
    }

    internal static bool AllowsHorizontalOverflowRight(IRange range)
    {
        if (range.DisplayStyle.WrapText)
            return false;
        return GetEffectiveHorizontalStringAlignment(range) == StringAlignment.Near;
    }

    internal static bool AllowsHorizontalOverflowLeft(IRange range)
    {
        if (range.DisplayStyle.WrapText)
            return false;
        return GetEffectiveHorizontalStringAlignment(range) == StringAlignment.Far;
    }

    internal static bool HasPlainDisplayContent(IRange range)
    {
        return !string.IsNullOrEmpty(GetDisplayText(range));
    }

    internal void PaintPlainTextForLayout(Graphics graphics, Rectangle layoutRectangle)
    {
        PaintInner(graphics, layoutRectangle);
    }

    public override void PaintInner(Graphics graphics, Rectangle rectangle)
    {
        if (Range is null)
        {
            return;
        }

        string text = GetDisplayText(Range);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Worksheet worksheet = (Worksheet)Range.Worksheet;
        IStyle? formatConditionStyle = worksheet.FormatConditionStyleModel.GetValue(Range.StartRow, Range.StartColumn);
        IFont cellFont = ResolveCellFont(Range, formatConditionStyle);

        using System.Drawing.Font font = CreateDrawingFont(cellFont, worksheet.Zoom);
        Color textColor = cellFont.Color ?? Consts.DefaultColor;
        using StringFormat format = CreateStringFormat(Range);
        using Brush brush = new SolidBrush(textColor);
        // graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        graphics.DrawString(text, font, brush, rectangle, format);
    }

    protected override Size GetPreferredSize(Graphics graphics)
    {
        if (Range is null)
        {
            return Size.Empty;
        }

        string text = GetDisplayText(Range);
        if (string.IsNullOrEmpty(text))
        {
            return Size.Empty;
        }

        Worksheet worksheet = (Worksheet)Range.Worksheet;
        IStyle? formatConditionStyle = worksheet.FormatConditionStyleModel.GetValue(Range.StartRow, Range.StartColumn);
        IFont cellFont = ResolveCellFont(Range, formatConditionStyle);

        using System.Drawing.Font font = CreateDrawingFont(cellFont, worksheet.Zoom);
        using StringFormat measureFormat = CreateStringFormat(Range);
        // Match DrawString layout; when Wrap Text is on, bound width to the cell span so height matches wrapped paint.
        // Cells[r,c] is always 1×1; for merged regions use MergeArea width (all columns in the merge).
        float layoutWidth = ushort.MaxValue;
        if (Range.DisplayStyle.WrapText)
            layoutWidth = CellViewMeasureLayout.GetPreferredMeasureWidthPixels(Range, worksheet);

        SizeF sizeF = graphics.MeasureString(text, font, new SizeF(layoutWidth, ushort.MaxValue), measureFormat);
        // GDI+ can draw slightly wider than MeasureString for bold/some glyphs; small margin avoids last-char clip.
        int w = (int)Math.Ceiling(sizeF.Width) + 4;
        int h = (int)Math.Ceiling(sizeF.Height) + 2;
        return new Size(w, h);
    }

    private static IFont ResolveCellFont(IRange range, IStyle? formatConditionStyle)
    {
        IFont cellFont = range.Font;
        if (formatConditionStyle is { IncludeFont: true })
        {
            cellFont = formatConditionStyle.Font;
        }

        return cellFont;
    }

    private static System.Drawing.Font CreateDrawingFont(IFont cellFont, float zoom)
    {
        FontStyle fontStyle = FontStyle.Regular;
        if (cellFont.StrikeThrough is true) fontStyle |= FontStyle.Strikeout;
        if (cellFont.Italic is true) fontStyle |= FontStyle.Italic;
        if (cellFont.Underline is true) fontStyle |= FontStyle.Underline;
        if (cellFont.Bold is true) fontStyle |= FontStyle.Bold;

        string fontName = cellFont.Name ?? Consts.DefaultFontName;
        float fontSize = (cellFont.Size ?? Consts.DefaultFontSize) * zoom;
        return new System.Drawing.Font(fontName, fontSize, fontStyle);
    }

    private static StringFormat CreateStringFormat(IRange cellRange)
    {
        StringAlignment alignment = GetEffectiveHorizontalStringAlignment(cellRange);
        StringAlignment lineAlignment = cellRange.VerticalAlignment switch
        {
            XlVAlign.xlVAlignTop => StringAlignment.Near,
            XlVAlign.xlVAlignCenter => StringAlignment.Center,
            XlVAlign.xlVAlignBottom => StringAlignment.Far,
            _ => StringAlignment.Near
        };
        StringFormat format = new()
        {
            LineAlignment = lineAlignment,
            Alignment = alignment,
        };

        // Default GDI+ layout wraps at the layout rectangle; row only shows one line → rest is clipped.
        // Excel default is single-line until Wrap Text is on.
        if (!cellRange.DisplayStyle.WrapText)
            format.FormatFlags |= StringFormatFlags.NoWrap;

        return format;
    }

    private static StringAlignment GetEffectiveHorizontalStringAlignment(IRange cellRange)
    {
        return cellRange.HorizontalAlignment switch
        {
            XlHAlign.xlHAlignLeft => StringAlignment.Near,
            XlHAlign.xlHAlignCenter => StringAlignment.Center,
            XlHAlign.xlHAlignRight => StringAlignment.Far,
            XlHAlign.xlHAlignGeneral => IsGeneralNumericDisplay(cellRange) ? StringAlignment.Far : StringAlignment.Near,
            _ => StringAlignment.Near
        };
    }

    private static bool IsGeneralNumericDisplay(IRange range)
    {
        if (range.Text is not null)
            return false;
        object? v = range.Value;
        if (v is null)
            return false;
        return v is sbyte or byte or short or ushort or int or uint or long or ulong or nint or nuint
            or float or double or decimal or Half
            or DateTime or DateTimeOffset or TimeSpan;
    }

    /// <summary>
    /// Same display string as <c>WorksheetView.PaintCell</c>: prefer <see cref="IRange.Text"/>; otherwise format
    /// <see cref="IRange.Value"/> like <see cref="Range"/> (number format / <see cref="object.ToString"/>), skipping rich types.
    /// </summary>
    private static string GetDisplayText(IRange range)
    {
        string? text = range.Text;
        if (text is not null)
        {
            return text;
        }

        object? value = range.Value;
        if (value is null)
        {
            return string.Empty;
        }

        if (value is RichString or MarkdownValue or SimpleRichString)
        {
            return string.Empty;
        }

        string? numberFormat = range.NumberFormat;
        if (numberFormat is not null)
        {
            return new NumberFormatter(numberFormat).Format(value);
        }

        return value.ToString() ?? string.Empty;
    }
}
