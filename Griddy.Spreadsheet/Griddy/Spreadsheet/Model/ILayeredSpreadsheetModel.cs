using System.Diagnostics;

namespace Griddy.Spreadsheet.Model;

public interface ILayeredSpreadsheetModel<T, D>
{
    T GlobalValue { get; set; }
    void SetValue(int row, int column, D value);
    T GetValue(int row, int column);
    void SetRowValue(int row, D value);
    void SetColumnValue(int column, D value);
    void SetRangeValue(int startRow, int startColumn, int endRow, int endColumn, D value);
}
