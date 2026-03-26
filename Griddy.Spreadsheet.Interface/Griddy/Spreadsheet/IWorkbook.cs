namespace Griddy.Spreadsheet
{
    public interface IWorkbook
    {
        IWorksheet ActiveWorksheet { get;}
        IWorksheet CreateWorksheet(string name = "");
        IWorksheetCollection Worksheets { get; }
        IStyles Styles { get; }
        void Save();
        void SaveAs(string fileName, XlFileFormat fileFormat = XlFileFormat.xlWorkbookDefault);
    }
}