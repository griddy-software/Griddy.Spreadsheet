namespace Griddy.Spreadsheet;

public interface INamedRange
{
    string Name { get; set; }
    string Comment { get; set; }
    string RefersTo { get; set; }
    int Index { get; }
    bool Visible { get; set; }
    bool Delete();
}