namespace Griddy.Spreadsheet.Model;

public interface ISheetRangeModel<T>
{
    T? GetValue(int startRow, int startColumn);
    
    void SetValue(int startRow, int startColumn, int endRow, int endColumn, T value);

    void DeleteValue(int startRow, int startColumn, int endRow, int endColumn);

    IEnumerator<(int startRow, int startColumn,int endRow,int endColumn, T)> Query(int startRow, int startColumn, int endRow, int endColumn);
    
    (int startRow, int startColumn, int endRow, int endColumn, T value)? QueryPoint(int row, int column);

    void Clear();
}