using Griddy.CalcEngine;
using Griddy.Spreadsheet.Save;

namespace Griddy.Spreadsheet;

public partial class Workbook : IWorkbook
{
    public IWorksheetCollection Worksheets { get; } = null!;
    public IStyles Styles { get; private set; } = null!;
    internal RecursiveDescentEngine CalcEngine { get; } = new();

    public IWorksheet ActiveWorksheet
    {
        get { return Worksheets.FirstOrDefault(x => ((Worksheet)x).IsActive); }
    }

    public Workbook()
    {
        Worksheets = new WorksheetCollection(this);
        Styles = new Styles();
        Initialization();
        IWorksheet worksheet = CreateWorksheet();
        worksheet.Activate();
        CalcEngine.CalcDataProvider = new CalcDataProvider(this);
    }

    private void Initialization()
    {
        Styles = new Styles();
        // Initialize built-in styles
        BuiltInStyles.InitializeBuiltInStyles((Styles)Styles);
        
    }

    public void Save()
    {
        var fileName = "Workbook.xlsx";
        if (File.Exists(fileName))
        {
            File.Delete(fileName);
        }

        SaveAs(fileName, XlFileFormat.xlOpenXMLWorkbook);
    }

    public void SaveAs(string fileName, XlFileFormat fileFormat = XlFileFormat.xlWorkbookDefault)
    {
        switch (fileFormat)
        {
            case XlFileFormat.xlOpenXMLWorkbook:
            case XlFileFormat.xlOpenXMLStrictWorkbook:
                new WorkbookXlsxSaver(this).Save(fileName);
                break;
            case XlFileFormat.xlXMLSpreadsheet:
                new WorkbookXmlSaver(this).Save(fileName);
                break;
            case XlFileFormat.xlExcel8:
                new WorkbookXlsSaver(this).Save(fileName);
                break;
            default:
                throw new NotSupportedException($"文件格式 {fileFormat} 不受支持。仅支持 xlsx, xls, xml 格式。");
        }
    }

    public IWorksheet CreateWorksheet(string name = "")
    {
        if (string.IsNullOrEmpty(name))
        {
            name = GenerateWorksheetName();
        }

        var worksheet = new Worksheet(Worksheets, name);
        Worksheets.Add(worksheet);
        return worksheet;
    }

    private string GenerateWorksheetName()
    {
        var name = 1;
        while (true)
        {
            var nameStr = $"Sheet{name}";
            if (Worksheets.All(x => x.Name != nameStr))
            {
                return nameStr;
            }

            name++;
        }
    }
}