namespace Griddy.Spreadsheet.Model;

public interface ISheetIntervalModel<T>
{
    void SetValue(int startIndex, int endIndex, T? value);
    T? GetValue(int index);
    IEnumerable<(int, int, T?)> GetValues(int startIndex, int endIndex);
    void DeleteValue(int startIndex, int endIndex);
}