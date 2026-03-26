namespace Griddy.Spreadsheet;

public class ColumnWidthEventArgs : EventArgs
{
    public short Width { get; }
    public int StartColumn { get; }
    public int EndColumn { get; }

    public ColumnWidthEventArgs(int startColumn, int endColumn, short width)
    {
        StartColumn = startColumn;
        EndColumn = endColumn;
        Width = width;
    }

    public override string ToString()
    {
        return $"StartColumn: {StartColumn}, EndColumn: {EndColumn}, Width: {Width}";
    }
}

public class RowHeightEventArgs : EventArgs
{
    public int Height { get; }
    public int StartRow { get; }
    public int EndRow { get; }

    public RowHeightEventArgs(int startRow, int endRow, int height)
    {
        StartRow = startRow;
        EndRow = endRow;
        Height = height;
    }

    public override string ToString()
    {
        return $"StartRow: {StartRow}, EndRow: {EndRow}, Height: {Height}";
    }
}

public class ZoomEventArgs(IWorksheet worksheet,float zoom) : EventArgs
{
    public IWorksheet Worksheet { get; private set; } = worksheet; 
    public float Zoom { get; private set; } = zoom;
}