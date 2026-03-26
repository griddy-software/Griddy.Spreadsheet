namespace Griddy.Spreadsheet;

public class CellRangeAddress
{
    public string SheetName { get; private set; } = string.Empty;
    public int StartRow { get; private set; }
    public int StartColumn { get; private set; }
    public int EndRow { get; private set; }
    public int EndColumn { get; private set; }

    public CellRangeAddress(string sheetName, int startRow, int startColumn, int endRow, int endColumn)
    {
        StartRow = startRow;
        StartColumn = startColumn;
        EndRow = endRow;
        EndColumn = endColumn;
    }

    public bool IsFullColumnRange()
    {
        return (StartRow == 0 && EndRow == 65535) || (StartRow == -1 && EndRow == -1);
    }

    public bool IsFullRowRange()
    {
        return (StartColumn == 0 && EndColumn == 255) || (StartColumn == -1 && EndColumn == -1);
    }

    public bool IsInRange(int rowIndex, int columnIndex)
    {
        return (rowIndex >= StartRow && rowIndex <= EndRow) && (columnIndex >= StartColumn && columnIndex <= EndColumn);
    }

    public bool ContainsRow(int rowIndex)
    {
        return (rowIndex >= StartRow && rowIndex <= EndRow);
    }

    public bool ContainsColumn(int columnIndex)
    {
        return (columnIndex >= StartColumn && columnIndex <= EndColumn);
    }

    public static CellRangeAddress ValueOf(string refString)
    {
        int seq = refString.IndexOf(':');
        CellReference a;
        CellReference b;
        if (seq == -1)
        {
            a = new CellReference(refString);
            b = a;
        }
        else
        {
            a = new CellReference(refString.Substring(0, seq));
            b = new CellReference(refString.Substring(seq + 1));
        }
        return new CellRangeAddress(a.SheetName, a.Row, a.Column, b.Row, b.Column);
    }
    
    #region override
    public override string ToString()
    {
        //TODO:
        throw new NotImplementedException();
    }

    #endregion
}
