namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Workbook XLS 格式保存器
/// </summary>
internal class WorkbookXlsSaver : WorkbookSaverBase
{
    public WorkbookXlsSaver(Workbook workbook) : base(workbook)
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
        
        // XLS 是二进制格式，实现较复杂
        // 为了简化，我们将 XLS 格式保存为 XML Spreadsheet 格式（Excel 可以打开）
        // 如果需要真正的二进制 XLS 格式，建议使用 NPOI 等第三方库
        var xmlSaver = new WorkbookXmlSaver(Workbook);
        xmlSaver.Save(fileName);
    }
}

