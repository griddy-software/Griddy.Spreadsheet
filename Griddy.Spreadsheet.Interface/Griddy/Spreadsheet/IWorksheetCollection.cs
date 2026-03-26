namespace Griddy.Spreadsheet
{
    public interface IWorksheetCollection: IList<IWorksheet>
    {
        IWorkbook Workbook { get; }
        IWorksheet this[string name] { get; }
        new IWorksheet this[int index] { get; }
    }
}