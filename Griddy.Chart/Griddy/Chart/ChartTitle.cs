namespace Griddy.Chart;

public class ChartTitle
{
    public string Caption { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public XlHAlign HorizontalAlignment { get; set; } = XlHAlign.xlHAlignCenter;
    public XlVAlign VerticalAlignment { get; set; } = XlVAlign.xlVAlignBottom;
    //Returns the width, in points, of the object. Read-only.
    public double Width { get; } = 0;
    //Returns the height, in points, of the object. Read-only.
    public double Height { get; } = 0;
}