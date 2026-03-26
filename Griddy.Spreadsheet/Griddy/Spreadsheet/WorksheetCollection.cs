namespace Griddy.Spreadsheet;

public class WorksheetCollection : List<IWorksheet>, IWorksheetCollection
{
    public IWorkbook Workbook { get; private set; }

    internal WorksheetCollection(IWorkbook workbook)
    {
        Workbook = workbook;
    }

    public IWorksheet this[string name]
    {
        get
        {
            return this.Find(x => x.Name == name) is not IWorksheet worksheet
                ? throw new ArgumentException($"Worksheet with name '{name}' does not exist.", "name")
                : worksheet;
        }
    }

    public new IWorksheet this[int index]
    {
        get
        {
            if (index < 0 || index >= Count)
                throw new ArgumentOutOfRangeException("index");
            return base[index];
        }
    }
}