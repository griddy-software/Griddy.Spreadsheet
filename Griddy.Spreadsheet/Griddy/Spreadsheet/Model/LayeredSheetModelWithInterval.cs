using System.Diagnostics;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Model;

public class LayeredSheetModelWithInterval<T> : ILayeredSheetModelWithInternal<T>
{
    private Dictionary<int, T> _cells = new();
    private IntervalTreeUInt<T?> rowIntervalSet = new();
    private IntervalTreeUInt<T?> columnIntervalSet = new();

    private T _defaultValue;
    public T DefaultValue
    {
        get
        {
            return _defaultValue;
        }
        set
        {
            
        }
    }

    internal IWorksheet Worksheet { get; set; } = null!;

    public LayeredSheetModelWithInterval(IWorksheet worksheet)
    {
        Worksheet = worksheet;
    }

    public T? GetValue(int row, int column)
    {
        int rowCoordinate = WorkSheetHelper.ConvertToRowCoordinate(Worksheet, row, column);
        if (_cells.TryGetValue(rowCoordinate, out var value))
        {
            return value;
        }

        return rowIntervalSet.GetValueAtPoint((uint)rowCoordinate);
    }

    public void SetValue(int row, int column, T value)
    {
        Debug.Assert(row >= 0 && row < Worksheet.MaxRowCount);
        Debug.Assert(column >= 0 && column < Worksheet.MaxColumnCount);
        
    }

    public void SetValue(int startRow, int startColumn, int endRow, int endColumn, T value)
    {
        throw new NotImplementedException();
    }

    public void DeleteValue(int row, int column)
    {
        throw new NotImplementedException();
    }

    public void DeleteValue(int startRow, int startColumn, int endRow, int endColumn)
    {
        throw new NotImplementedException();
    }
}