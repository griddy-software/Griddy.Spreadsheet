using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Model;

public class SheetIntervalModel<T> : ISheetIntervalModel<T> 
{
    private NonOverlappingIntervalTree<int, T> _intervalTree = new();
    
    public void SetValue(int startIndex, int endIndex, T? value)
    {
        _intervalTree.Insert(startIndex, endIndex, value);
    }

    public T? GetValue(int index)
    {
        var interval = _intervalTree.QueryPoint(index);
        return interval == null ? default(T?) : interval.Value.Value;
    }

    public IEnumerable<(int, int, T?)> GetValues(int startIndex, int endIndex)
    {
        var intervals = _intervalTree.QueryOverlapping(startIndex, endIndex);
        return intervals.Select(interval => (interval.Low, interval.High, interval.Value));
    }

    public void DeleteValue(int startIndex, int endIndex)
    {
        _intervalTree.Delete(startIndex, endIndex);
    }
}