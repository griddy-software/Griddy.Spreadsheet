namespace Griddy.Spreadsheet.Model;

public class DefaultSheetRangeModel<T> : ISheetRangeModel<T> where T : IEquatable<T>
{
    private KCRectStorage<T> storage = new KCRectStorage<T>();

    /// <summary>所有已存储矩形的外接矩形（与 <see cref="KCRectStorage{T}.UsedArea"/> 一致）。</summary>
    internal (int startRow, int startCol, int endRow, int endCol)? UsedAreaBounds => storage.UsedArea;
    public T? GetValue(int startRow, int startColumn)
    {
        return storage.Contains(startRow, startColumn);
    }

    public void SetValue(int startRow, int startColumn, int endRow, int endColumn, T value)
    {
        storage.Insert(startRow, startColumn, endRow, endColumn, value);
    }

    public void Delete(int startRow, int startColumn, int endRow, int endColumn)
    {
        storage.Remove([(startRow, startColumn, endRow, endColumn)], default!);
    }
    
    public IEnumerator<(int, int, int, int, T)> Query(int startRow, int startColumn, int endRow, int endColumn)
    {
        return storage.IntersectingPairs(startRow, startColumn, endRow, endColumn).GetEnumerator();
    }

    public (int startRow, int startColumn, int endRow, int endColumn, T value)? QueryPoint(int row, int column)
    {
        return storage.ContainedPair(row, column);
    }

    public void Clear()
    {
        storage.Clear();
    }

    public void DeleteValue(int startRow, int startColumn, int endRow, int endColumn)
    {
        storage.Remove([(startRow, startColumn, endRow, endColumn)], default!);
    }
}