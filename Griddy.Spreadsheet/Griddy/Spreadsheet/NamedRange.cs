namespace Griddy.Spreadsheet;

public class NamedRange : INamedRange
{
    public string Name { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public string RefersTo { get; set; } = string.Empty;
    public int Index { get; }
    public bool Visible { get; set; }
    internal INamedRanges NamedRanges { get; set; } = null!;
    public bool Delete()
    {
        return NamedRanges.Remove(this);
    }
}