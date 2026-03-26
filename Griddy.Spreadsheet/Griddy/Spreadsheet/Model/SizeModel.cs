namespace Griddy.Spreadsheet.Model;

public abstract class SizeModel : ISizeModel
{
    internal IWorksheet Worksheet { get; private set; }

    protected SizeModel(IWorksheet worksheet)
    {
        Worksheet = worksheet;
    }

    public abstract void SetSize(int index, short size);
    public abstract void SetSize(int start, int end, short size);
    public abstract short GetSize(int index);
}