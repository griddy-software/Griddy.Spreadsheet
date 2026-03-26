namespace Griddy.Spreadsheet;

public interface IHyperlinks : IList<IHyperlink>
{
    new IHyperlink this[int index] { get; }
    void Add(object anchor, string address, string subAddress = "", string screenTip = "", string textToDisplay = "");
    void Delete();
}