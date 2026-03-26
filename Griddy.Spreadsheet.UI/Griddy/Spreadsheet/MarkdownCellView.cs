using System.Diagnostics;
using System.Drawing;
using Griddy.Forms;
using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet;

public class MarkdownCellView : CellView
{
    public MarkdownCellView(IRange range) : base(range)
    {
    }

    private const int MaxMeasureLayoutWidth = 8192;

    protected override Size GetPreferredSize(Graphics graphics)
    {
        if (Range is null)
            return Size.Empty;

        if (Range.Value is not MarkdownValue md || string.IsNullOrEmpty(md.Value))
            return Size.Empty;

        Worksheet worksheet = (Worksheet)Range.Worksheet;
        IStyle? formatConditionStyle = worksheet.FormatConditionStyleModel.GetValue(Range.StartRow, Range.StartColumn);
        IFont cellFont = Range.Font;
        if (formatConditionStyle is { IncludeFont: true })
            cellFont = formatConditionStyle.Font;

        using System.Drawing.Font measureFont = CreateDrawingFont(cellFont, worksheet.Zoom);

        MarkdownViewer viewer = new MarkdownViewer();
        viewer.Font = measureFont;
        viewer.MarkdownText = md.Value;
        try
        {
            int layoutW = CellViewMeasureLayout.GetPreferredMeasureWidthPixels(Range, worksheet);
            layoutW = Math.Min(layoutW, MaxMeasureLayoutWidth);
            return viewer.GetPreferredSize(new Size(layoutW, 0));
        }
        finally
        {
            viewer.MarkdownText = string.Empty;
        }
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

    public override void PaintInner(Graphics graphics, Rectangle rectangle)
    {
        int width = rectangle.Width;
        int height = rectangle.Height;
        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(width, height);
            MarkdownViewer markdownViewer = new MarkdownViewer();
            markdownViewer.Width = width;
            markdownViewer.Height = height;
            //markdownViewer.BackColor = Color.White;
            object? cellValue = Range.Value;
            Debug.Assert(cellValue is MarkdownValue);
            markdownViewer.MarkdownText = ((MarkdownValue)cellValue).Value;

            markdownViewer.DrawToBitmap(bitmap, new Rectangle(0, 0, width, height));

            graphics.DrawImage(bitmap, rectangle.X, rectangle.Y);
        }
        catch (Exception)
        {
            //todo log
        }
        finally
        {
            bitmap?.Dispose();
        }
    }
}
