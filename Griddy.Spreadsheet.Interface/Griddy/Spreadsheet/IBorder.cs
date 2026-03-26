namespace Griddy.Spreadsheet;

public interface IBorder : IEquatable<IBorder>,ICloneable
{
    System.Drawing.Color Color { get; set; }
    X1LineStyle LineStyle { get; set; }
    XlBorderWeight Weight { get; set; }
}