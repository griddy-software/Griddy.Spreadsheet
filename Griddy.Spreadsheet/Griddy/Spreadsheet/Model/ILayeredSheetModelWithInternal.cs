namespace Griddy.Spreadsheet.Model;

public interface ILayeredSheetModelWithInternal<T>
{
    T DefaultValue { get; set; }
    T? GetValue(int row, int column);
    void SetValue(int row, int column, T value);
    void SetValue(int startRow, int startColumn, int endRow, int endColumn, T value);
    void DeleteValue(int row, int column);
    void DeleteValue(int startRow, int startColumn, int endRow, int endColumn);
}