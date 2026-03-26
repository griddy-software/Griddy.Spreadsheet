using System.Diagnostics;

namespace Griddy.Spreadsheet;

public class RichStringCellView : CellView
{
    public static readonly RichTextBox DefaultRichTextBox = new RichTextBox();
    public RichStringCellView(IRange range) : base(range)
    {
    }

    protected override Size GetPreferredSize(Graphics graphics)
    {
        if (Range?.Value is not RichString richString)
            return Size.Empty;

        Worksheet worksheet = (Worksheet)Range.Worksheet;
        int layoutW = CellViewMeasureLayout.GetPreferredMeasureWidthPixels(Range, worksheet);

        using var rtb = new RichTextBox();
        rtb.CreateControl();
        rtb.WordWrap = true;
        rtb.Multiline = true;
        rtb.ScrollBars = RichTextBoxScrollBars.None;
        try
        {
            rtb.Rtf = richString.ToRtf();
            // Column AutoFit uses Width; Row AutoFit uses Height. Measuring only at layoutW (current
            // merge/column width) can tie preferred width to that box and under-report intrinsic width.
            const int intrinsicMeasureWidth = 16384;
            rtb.Width = intrinsicMeasureWidth;
            rtb.Height = int.MaxValue;
            Size intrinsic = rtb.PreferredSize;

            rtb.Width = layoutW;
            rtb.Height = int.MaxValue;
            Size wrapped = rtb.PreferredSize;

            return new Size(intrinsic.Width, wrapped.Height);
        }
        catch (Exception)
        {
            return Size.Empty;
        }
    }

    public override void PaintInner(Graphics g, Rectangle rectangle)
    {
        int width = rectangle.Width;
        int height = rectangle.Height;
        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(width, height);

            DefaultRichTextBox.Width = width;
            DefaultRichTextBox.Height = height;
            DefaultRichTextBox.WordWrap = true;
            DefaultRichTextBox.Multiline = true;
            DefaultRichTextBox.ScrollBars = RichTextBoxScrollBars.None;
            object? cellValue = Range.Value;
            Debug.Assert(cellValue is RichString);
            RichString richString = (RichString)cellValue;
            DefaultRichTextBox.Rtf = richString.ToRtf();

            DefaultRichTextBox.DrawToBitmap(bitmap, new Rectangle(0, 0, width, height));

            g.DrawImage(bitmap, rectangle.X, rectangle.Y);
        }
        catch (Exception)
        {
            //todo log
        }
        finally
        {
            bitmap?.Dispose();
            DefaultRichTextBox.Clear();
        }
    }
}