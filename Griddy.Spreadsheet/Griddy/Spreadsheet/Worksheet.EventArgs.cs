namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    public class WorksheetEventArgs : EventArgs
    {
        public IWorksheet Worksheet { get; }

        public WorksheetEventArgs(IWorksheet worksheet)
        {
            this.Worksheet = worksheet;
        }
    }

    #region Cell

    public class CellClickEventArgs : EventArgs
    {
        public int RowIndex { get; }
        public int ColumnIndex { get; }
        public MouseButtons MouseButton { get; }

        public CellClickEventArgs(int rowIndex, int columnIndex, MouseButtons mouseButton)
        {
            RowIndex = rowIndex;
            ColumnIndex = columnIndex;
            MouseButton = mouseButton;
        }

        public override string ToString()
        {
            return $"RowIndex: {RowIndex}, ColumnIndex: {ColumnIndex}, MouseButton: {MouseButton}";
        }
    }

    public class CellEventArgs : EventArgs
    {
        public int RowIndex { get; }
        public int ColumnIndex { get; }

        public CellEventArgs(int rowIndex, int columnIndex)
        {
            RowIndex = rowIndex;
            ColumnIndex = columnIndex;
        }

        public override string ToString()
        {
            return $"RowIndex: {RowIndex}, ColumnIndex: {ColumnIndex}";
        }
    }

    public class RangeEventArgs : EventArgs
    {
        public readonly IRange Range;

        public RangeEventArgs(IRange range)
        {
            this.Range = range;
        }

        public override string ToString()
        {
            return $"Range: {Range}";
        }
    }

    public class CellCancelEventArgs : CellEventArgs
    {
        public bool Cancel { get; set; } = false;

        public CellCancelEventArgs(int rowIndex, int columnIndex, bool cancel)
            : base(rowIndex, columnIndex)
        {
            Cancel = cancel;
        }

        public override string ToString()
        {
            return $"RowIndex: {RowIndex}, ColumnIndex: {ColumnIndex}, Cancel: {Cancel}";
        }
    }

    #endregion
}