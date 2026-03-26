namespace Griddy.Spreadsheet.Model;

public class DefaultSheetModel<T>(IWorksheet worksheet) : AbstractSheetModel<T>(worksheet)
{
    private readonly KCPointStorage<T> _pointStorage = new();

    public override void SetValue(int row, int column, T value)
    {
        _pointStorage.Insert(row, column, value);
    }

    public override T? GetValue(int row, int column)
    {
        return _pointStorage.Lookup(row, column, default(T));
    }

    public override void DeleteValue(int row, int column)
    {
        _pointStorage.Take(row, column);
    }

    public override void DeleteValue(int startRow, int startColumn, int endRow, int endColumn)
    {
        _pointStorage.RemoveRows(startRow, endRow);
        _pointStorage.RemoveColumns(startColumn, endColumn);
    }

    public override int Count => _pointStorage.Count;

    public override void Clear()
    {
        _pointStorage.Clear();
    }

    public override IEnumerator<T> GetEnumerator()
    {
        return _pointStorage.GetEnumerator();
    }

    /// <summary>遍历所有非空单元格坐标（与 <see cref="KCPointStorage{T}.Entries"/> 一致）。</summary>
    internal IEnumerable<(int row, int col, T value)> EnumerateCellEntries() => _pointStorage.Entries();

    public override void InsertRows(int position, int number)
    {
        _pointStorage.InsertRows(position, number);
    }
    
    public override void InsertColumns(int position, int number)
    {
        _pointStorage.InsertColumns(position, number);
    }
    public override void DeleteRows(int position, int number)
    {
        _pointStorage.RemoveRows(position, number);
    }
    public override void DeleteColumns(int position, int number)
    {
        _pointStorage.RemoveColumns(position, number);
    }
}