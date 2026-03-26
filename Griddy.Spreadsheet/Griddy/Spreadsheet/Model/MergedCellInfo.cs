namespace Griddy.Spreadsheet.Model;

/// <summary>
/// 合并单元格信息
/// 存储合并区域的边界信息
/// </summary>
public class MergedCellInfo
{
    public int StartRow { get; }
    public int StartColumn { get; }
    public int EndRow { get; }
    public int EndColumn { get; }
    
    public MergedCellInfo(int startRow, int startColumn, int endRow, int endColumn)
    {
        if (startRow > endRow || startColumn > endColumn)
            throw new ArgumentException("Start coordinates must be less than or equal to end coordinates");
            
        StartRow = startRow;
        StartColumn = startColumn;
        EndRow = endRow;
        EndColumn = endColumn;
    }
    
    /// <summary>
    /// 获取合并区域内的单元格数量
    /// </summary>
    public long CellCount => (long)(EndRow - StartRow + 1) * (EndColumn - StartColumn + 1);
    
    /// <summary>
    /// 判断指定单元格是否在合并区域内
    /// </summary>
    public bool Contains(int row, int column)
    {
        return row >= StartRow && row <= EndRow && 
               column >= StartColumn && column <= EndColumn;
    }
    
    /// <summary>
    /// 判断指定单元格是否是合并区域的左上角单元格
    /// </summary>
    public bool IsTopLeftCell(int row, int column)
    {
        return row == StartRow && column == StartColumn;
    }
    
    public override bool Equals(object? obj)
    {
        if (obj is MergedCellInfo other)
        {
            return StartRow == other.StartRow &&
                   StartColumn == other.StartColumn &&
                   EndRow == other.EndRow &&
                   EndColumn == other.EndColumn;
        }
        return false;
    }
    
    public override int GetHashCode()
    {
        return HashCode.Combine(StartRow, StartColumn, EndRow, EndColumn);
    }
    
    public override string ToString()
    {
        return $"Merged[{StartRow},{StartColumn}:{EndRow},{EndColumn}]";
    }
}

