using System.Diagnostics;
using System.Drawing;
using Griddy.Forms;

namespace Griddy.Spreadsheet;

public class SimpleRichStringCellView : CellView
{
    public static readonly SimpleRichTextBox DefaultRichTextBox = new SimpleRichTextBox();

    public SimpleRichStringCellView(IRange range) : base(range)
    {
    }

    protected override Size GetPreferredSize(Graphics graphics)
    {
        if (Range?.Value is not SimpleRichString richString)
            return Size.Empty;

        // Dedicated instance; avoid the static paint box so layout never races with PaintInner.
        Worksheet worksheet = (Worksheet)Range.Worksheet;
        int layoutW = CellViewMeasureLayout.GetPreferredMeasureWidthPixels(Range, worksheet);

        using var box = new SimpleRichTextBox();
        box.CreateControl();
        try
        {
            box.Content = richString;
            // Column AutoFit uses Width; Row AutoFit uses Height. Measuring only with layoutW
            // (current merge/column width) makes SimpleRichTextBox wrap at that width, so
            // PreferredSize.Width stays tiny and AutoFitColumns shrinks the column (circular).
            Size intrinsic = box.GetPreferredSize(Size.Empty);
            Size wrapped = box.GetPreferredSize(new Size(layoutW, 0));
            return new Size(intrinsic.Width, wrapped.Height);
        }
        catch (Exception)
        {
            return Size.Empty;
        }
    }

    public override void PaintInner(Graphics graphics, Rectangle rectangle)
    {
        int width = rectangle.Width;
        int height = rectangle.Height;
        Bitmap? bitmap = null;
        try
        {
            bitmap = new Bitmap(width, height);
            DefaultRichTextBox.Width = width;
            DefaultRichTextBox.Height = height;
            DefaultRichTextBox.BackColor = Color.White;

            object? cellValue = Range.Value;
            Debug.Assert(cellValue is SimpleRichString);
            SimpleRichString richString = (SimpleRichString)cellValue;
            DefaultRichTextBox.Content = richString;
            DefaultRichTextBox.DrawToBitmap(bitmap, new Rectangle(0, 0, width, height));

            graphics.DrawImage(bitmap, rectangle.X, rectangle.Y);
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