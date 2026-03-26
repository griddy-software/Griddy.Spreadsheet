using Griddy.Spreadsheet.Save;

namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    internal bool IsActive = false;
    public void Activate()
    {
        foreach (var worksheet in this.WorksheetCollection)
        {
            if(worksheet.Equals(this))
            {
                IsActive = true;
                OnActivated();
            }
            else
            {
                ((Worksheet)worksheet).IsActive = false;
            }
        }
    }

    public void SaveAs(string fileName, XlFileFormat fileFormat)
    {
        // 验证文件格式
        if (fileFormat == XlFileFormat.xlWorkbookDefault)
        {
            fileFormat = XlFileFormat.xlOpenXMLWorkbook; // 默认为 xlsx
        }

        // 只支持 xlsx, xls, xml 格式
        if (fileFormat != XlFileFormat.xlOpenXMLWorkbook &&
            fileFormat != XlFileFormat.xlOpenXMLStrictWorkbook &&
            fileFormat != XlFileFormat.xlExcel8 &&
            fileFormat != XlFileFormat.xlXMLSpreadsheet)
        {
            throw new NotSupportedException($"文件格式 {fileFormat} 不受支持。仅支持 xlsx, xls, xml 格式。");
        }

        // 根据文件格式保存
        if (fileFormat == XlFileFormat.xlOpenXMLWorkbook || fileFormat == XlFileFormat.xlOpenXMLStrictWorkbook)
        {
            var saver = new WorksheetXlsxSaver(this);
            saver.Save(fileName);
        }
        else if (fileFormat == XlFileFormat.xlExcel8)
        {
            var saver = new WorksheetXlsSaver(this);
            saver.Save(fileName);
        }
        else if (fileFormat == XlFileFormat.xlXMLSpreadsheet)
        {
            var saver = new WorksheetXmlSaver(this);
            saver.Save(fileName);
        }
    }

}