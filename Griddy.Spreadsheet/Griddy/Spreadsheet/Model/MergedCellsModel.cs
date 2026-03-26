using Griddy.Spreadsheet.Common;


namespace Griddy.Spreadsheet.Model;

public class MergedCellsModel : IMergedCellsModel
{
    private readonly NonOverlappingRectangleTree<MergedCellInfo> _mergedTree = new();
    private readonly IWorksheet? _worksheet;

    public MergedCellsModel(IWorksheet? worksheet = null)
    {
        _worksheet = worksheet;
    }

    /// <summary>
    /// 合并指定区域为合并单元格
    /// </summary>
    public IRange? Merge(int startRow, int startColumn, int endRow, int endColumn)
    {
        // 单单元格不能合并
        if (startRow == endRow && startColumn == endColumn)
        {
            return null;
        }

        // 检查是否可以合并（不与现有合并区域重叠）
        var overlapping = _mergedTree.Search(new Rectangle(startRow, startColumn, endRow - startRow + 1, endColumn - startColumn + 1));
        if (overlapping.Count > 0)
        {
            // 如果与现有合并区域重叠，先取消重叠的合并区域
            foreach (var rectData in overlapping)
            {
                _mergedTree.Delete(rectData.Rect);
            }
        }
        var mergedInfo = new MergedCellInfo(startRow, startColumn, endRow, endColumn);
        _mergedTree.Insert(new Rectangle(startRow, startColumn, endRow - startRow + 1, endColumn - startColumn + 1), mergedInfo);
        if (_worksheet != null)
        {
            return new Range((Worksheet)_worksheet, startRow, startColumn, endRow, endColumn);
        }

        return null;

    }
    public void UnMerge(int startRow, int startColumn, int endRow, int endColumn)
    {
        _mergedTree.Delete(new Rectangle(startRow, startColumn, endRow - startRow + 1, endColumn - startColumn - 1));
    }

    public void UnMerge(int row, int column)
    {
        var rect = _mergedTree.SearchPoint(row, column);
        if (rect.HasValue)
        {
            MergedCellInfo mergedInfo = rect.Value.Data;
            _mergedTree.Delete(new Rectangle(mergedInfo.StartRow, mergedInfo.StartColumn, mergedInfo.EndRow - mergedInfo.StartRow + 1, mergedInfo.EndColumn - mergedInfo.StartColumn + 1));
        }
    }

    public IRange? GetMergedCell(int row, int column)
    {
        var rect = _mergedTree.SearchPoint(row, column);
        if (rect.HasValue && _worksheet != null)
        {
            var mergedInfo = rect.Value.Data;
            return new Range((Worksheet)_worksheet, mergedInfo.StartRow, mergedInfo.StartColumn, mergedInfo.EndRow, mergedInfo.EndColumn);
        }
        return null;
    }

    /// <summary>
    /// 查询指定区域是否与某个合并区域重叠或包含合并区域
    /// </summary>
    public List<IRange> GetMergedCell(int startRow, int startColumn, int endRow, int endColumn)
    {
        var overlapping = _mergedTree.Search(new Rectangle(startRow, startColumn, endRow - startRow + 1, endColumn - startColumn + 1));
        List<IRange> ranges = new List<IRange>();
        foreach (var rectangleData in overlapping)
        {
            MergedCellInfo mergedInfo = rectangleData.Data;
            IRange range = new Range(_worksheet, mergedInfo.StartRow, mergedInfo.StartColumn, mergedInfo.EndRow, mergedInfo.EndColumn);
            ranges.Add(range);
        }

        return ranges;
    }

    /// <summary>
    /// 查询指定单元格是否是合并区域的左上角单元格
    /// </summary>
    public bool IsTopLeftCell(int row, int column)
    {
        var rect = _mergedTree.SearchPoint(row, column);
        if (rect.HasValue)
        {
            var mergedInfo = rect.Value.Data;
            return mergedInfo.IsTopLeftCell(row, column);
        }

        return false;
    }

    /// <summary>
    /// 获取所有合并区域
    /// </summary>
    public IEnumerable<IRange> GetAllMergedCells()
    {
        var rectangles = _mergedTree.GetAll();
        if (_worksheet != null)
        {
            return rectangles.Select(rect =>
            {
                var mergedInfo = rect.Data;
                return (IRange)new Range((Worksheet)_worksheet, mergedInfo.StartRow, mergedInfo.StartColumn, mergedInfo.EndRow, mergedInfo.EndColumn);
            });
        }

        return Enumerable.Empty<IRange>();
    }

    /// <summary>
    /// 检查指定区域是否可以合并（不与现有合并区域重叠）
    /// </summary>
    public bool CanMerge(int startRow, int startColumn, int endRow, int endColumn)
    {
        // 单单元格不能合并
        if (startRow == endRow && startColumn == endColumn)
        {
            return false;
        }

        // 检查是否与现有合并区域重叠
        var overlapping = _mergedTree.Search(new Rectangle(startRow, startColumn, endRow - startRow + 1, endColumn - startColumn + 1));
        return overlapping.Count == 0;
    }

    public int Count => _mergedTree.Count;

    public bool IsEmpty => Count == 0;
}