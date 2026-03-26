namespace Griddy.Spreadsheet;

public interface IDisplayFormat
{
    IBorders Borders { get; }
    IFont Font { get; }
    XlHAlign HorizontalAlignment { get; }
    IInterior Interior { get; }
    bool ShrinkToFit { get; }
    IStyle Style { get; }
    XlVAlign VerticalAlignment { get; }
    bool WrapText { get; }
}