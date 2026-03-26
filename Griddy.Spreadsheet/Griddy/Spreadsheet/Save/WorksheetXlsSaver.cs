namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Worksheet XLS 格式保存器
/// </summary>
internal class WorksheetXlsSaver : WorksheetSaverBase
{
    public WorksheetXlsSaver(Worksheet worksheet) : base(worksheet)
    {
    }

    public override void Save(string fileName)
    {
        // 如果文件名没有扩展名，自动添加 .xml 扩展名（兼容 Windows、Linux、Mac）
        // 注意：XLS 格式实际保存为 XML Spreadsheet 格式
        if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
        {
            fileName = fileName + ".xml";
        }
        
        // XLS 格式保存为 XML Spreadsheet 格式
        var xmlSaver = new WorksheetXmlSaver(Worksheet);
        xmlSaver.Save(fileName);
    }
}

