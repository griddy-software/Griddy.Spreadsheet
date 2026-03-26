namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Workbook 保存器基类
/// </summary>
internal abstract class WorkbookSaverBase
{
    protected readonly Workbook Workbook;

    protected WorkbookSaverBase(Workbook workbook)
    {
        Workbook = workbook;
    }

    /// <summary>
    /// 保存工作簿到指定文件
    /// </summary>
    /// <param name="fileName">文件名</param>
    public abstract void Save(string fileName);
}

