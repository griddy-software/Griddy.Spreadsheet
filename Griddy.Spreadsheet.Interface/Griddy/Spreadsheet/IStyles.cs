namespace Griddy.Spreadsheet;

public interface IStyles : IList<IStyle>
{
    IStyle this[string name] { get; }
    // new IStyle this[int index] { get; }
}