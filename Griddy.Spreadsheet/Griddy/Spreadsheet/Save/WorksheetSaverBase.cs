namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Worksheet 保存器基类
/// </summary>
internal abstract class WorksheetSaverBase
{
    protected readonly Worksheet Worksheet;

    protected WorksheetSaverBase(Worksheet worksheet)
    {
        Worksheet = worksheet;
    }

    /// <summary>
    /// 保存工作表到指定文件
    /// </summary>
    /// <param name="fileName">文件名</param>
    public abstract void Save(string fileName);
}

