namespace Griddy.Spreadsheet.Model;

public interface ISheetModel<T> : IEnumerable<T>
{
    void SetValue(int row, int column, T value);
    void DeleteValue(int row, int column);
    void DeleteValue(int startRow, int startColumn, int endRow, int endColumn);
    T? GetValue(int row, int column);
    int Count { get; }
    void Clear();
}