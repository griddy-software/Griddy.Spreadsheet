namespace Griddy.Spreadsheet;

public interface IStyle : IEquatable<IStyle>, ICloneable
{
    string Name { get; }
    XlHAlign HorizontalAlignment { get; set; }
    XlVAlign VerticalAlignment { get; set; }
    IFont Font { get; set; }
    IInterior Interior { get; set; }
    IBorders Borders { get; set; }
    XlOrientation Orientation { get;set; }
    string NumberFormat { get; set; }
    bool Locked { get; set; }
    short IndentLevel { get; set; }
    bool WrapText { get; set; }
    bool ShrinkToFit { get; set; }
    bool IncludeAlignment { get; set; }
    bool IncludeBorder { get; set; }
    bool IncludeFont { get; set; }
    bool IncludeNumber { get; set; }
    bool IncludePatterns { get; set; }
    bool IncludeProtection { get; set; }
    void Delete();
}