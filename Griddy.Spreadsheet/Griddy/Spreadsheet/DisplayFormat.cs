namespace Griddy.Spreadsheet;

public class DisplayFormat : IDisplayFormat
{
    public IBorders Borders { get; }
    public IFont Font { get; }
    public XlHAlign HorizontalAlignment { get; }
    public IInterior Interior { get; }
    public bool ShrinkToFit { get; }
    public IStyle Style { get; }
    public XlVAlign VerticalAlignment { get; }
    public bool WrapText { get; }
}