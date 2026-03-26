namespace Griddy.Spreadsheet.Model;

public interface IMergedCellsModel
{
    /// <summary>
    /// 合并指定区域为合并单元格
    /// 如果与现有合并区域重叠，会自动处理重叠
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    /// <returns>合并后的 IRange，如果合并失败返回 null</returns>
    IRange? Merge(int startRow, int startColumn, int endRow, int endColumn);
    
    /// <summary>
    /// 取消合并指定区域
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    void UnMerge(int startRow, int startColumn, int endRow, int endColumn);
    
    /// <summary>
    /// 取消合并包含指定单元格的合并区域
    /// </summary>
    /// <param name="row">行索引</param>
    /// <param name="column">列索引</param>
    void UnMerge(int row, int column);
    
    /// <summary>
    /// 查询指定单元格是否属于某个合并区域
    /// </summary>
    /// <param name="row">行索引</param>
    /// <param name="column">列索引</param>
    /// <returns>如果属于合并区域，返回 IRange；否则返回 null</returns>
    IRange? GetMergedCell(int row, int column);
    
    /// <summary>
    /// 查询指定区域是否与某个合并区域重叠或包含合并区域
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    /// <returns>如果与合并区域重叠或包含合并区域，返回 IRange；否则返回 null</returns>
    List<IRange> GetMergedCell(int startRow, int startColumn, int endRow, int endColumn);
    
    /// <summary>
    /// 查询指定单元格是否是合并区域的左上角单元格
    /// </summary>
    /// <param name="row">行索引</param>
    /// <param name="column">列索引</param>
    /// <returns>如果是左上角单元格，返回 true</returns>
    bool IsTopLeftCell(int row, int column);
    
    /// <summary>
    /// 获取所有合并区域
    /// </summary>
    /// <returns>所有合并区域的信息</returns>
    IEnumerable<IRange> GetAllMergedCells();
    
    /// <summary>
    /// 检查指定区域是否可以合并（不与现有合并区域重叠）
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    /// <returns>如果可以合并，返回 true</returns>
    bool CanMerge(int startRow, int startColumn, int endRow, int endColumn);
}
