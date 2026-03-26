using System.Collections;
using Griddy.Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Model;

public abstract class AbstractSheetModel<T> : ISheetModel<T>,ISheetExModel
{
    internal IWorksheet Worksheet { get; private set; } = null!;

    public AbstractSheetModel(IWorksheet worksheet)
    {
        Worksheet = worksheet;
    }

    public abstract void SetValue(int row, int column, T value);
    public abstract T? GetValue(int row, int column);
    public abstract void DeleteValue(int row, int column);
    public abstract void DeleteValue(int startRow, int startColumn, int endRow, int endColumn);
    public abstract int Count { get; }
    public abstract void Clear();
    

    public abstract IEnumerator<T> GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
    
    #region ISheetExModel

    public abstract void InsertRows(int position, int number);
    public abstract void InsertColumns(int position, int number);
    public abstract void DeleteRows(int position, int number);
    public abstract void DeleteColumns(int position, int number);

    #endregion

}