using System.Text;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Workbook XML 格式保存器
/// </summary>
internal class WorkbookXmlSaver : WorkbookSaverBase
{
    public WorkbookXmlSaver(Workbook workbook) : base(workbook)
    {
    }

    public override void Save(string fileName)
    {
        // 如果文件名没有扩展名，自动添加 .xml 扩展名（兼容 Windows、Linux、Mac）
        if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
        {
            fileName = fileName + ".xml";
        }
        
        var xml = new StringBuilder();
        xml.AppendLine("<?xml version=\"1.0\"?>");
        xml.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
        xml.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
        xml.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
        xml.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
        xml.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\"");
        xml.AppendLine(" xmlns:html=\"http://www.w3.org/TR/REC-html40\">");
        
        // 为每个工作表创建 Worksheet 节点
        foreach (var worksheet in Workbook.Worksheets)
        {
            if (worksheet is Worksheet ws)
            {
                var writer = new WorksheetXmlWriter(ws);
                writer.Write(xml);
            }
        }
        
        xml.AppendLine("</Workbook>");
        
        File.WriteAllText(fileName, xml.ToString(), Encoding.UTF8);
    }
}

