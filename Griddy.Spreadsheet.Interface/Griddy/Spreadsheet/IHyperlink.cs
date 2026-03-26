namespace Griddy.Spreadsheet;

public interface IHyperlink : IEquatable<IHyperlink>
{
    string Name { get; }
    string Address { get; set; }
    string TextToDisplay { get; set; }
    IRange Range { get; }
    void Delete();
}