namespace Griddy.Spreadsheet;

public interface IBorders : IEnumerable<IBorder>, IEquatable<IBorders>,ICloneable
{
    IBorder this[XlBordersIndex index] { get; set; }
    System.Drawing.Color? Color { get; set; }
    X1LineStyle? LineStyle { get; set; }
    XlBorderWeight? Weight { get; set; }
}