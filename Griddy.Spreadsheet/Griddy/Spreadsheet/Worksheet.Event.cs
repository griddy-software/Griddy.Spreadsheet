namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    /// <summary>
    /// Raised when row/column visibility (hidden) or other layout metrics change in a way that
    /// is not covered by <see cref="RowHeightChanged"/> / <see cref="ColumnWidthChanged"/> alone.
    /// </summary>
    public event EventHandler? SheetLayoutMetricsInvalidated;

    internal void OnSheetLayoutMetricsInvalidated()
    {
        SheetLayoutMetricsInvalidated?.Invoke(this, EventArgs.Empty);
    }

    #region Cell Events

    public event EventHandler<CellClickEventArgs>? CellClick;
    public event EventHandler<CellClickEventArgs>? CellDoubleClick;
    public event EventHandler<CellEventArgs>? CellMouseEnter;
    public event EventHandler<CellEventArgs>? CellMouseLeave;

    public event EventHandler<CellCancelEventArgs>? CellBeginEdit;
    public event EventHandler<CellEventArgs>? CellEndEdit;
    public event EventHandler<RangeEventArgs>? Change;
    #endregion

    #region Column Events


    #endregion

    #region Row  Events

    

    #endregion
    
    public event EventHandler<WorksheetEventArgs>? Activated;
    
    internal void OnRowHeightChanged(int startRow, int endRow, int height)
    {
        RowHeightChanged?.Invoke(this, new RowHeightEventArgs(startRow, endRow, height));
    }

    internal void OnColumnWidthChanged(int startColumn, int endColumn, short width)
    {
        ColumnWidthChanged?.Invoke(this, new ColumnWidthEventArgs(startColumn, endColumn, width));
    }

    internal void OnActivated()
    {
        Activated?.Invoke(this, new WorksheetEventArgs(this));
    }
    internal void OnChange(IRange range)
    {
        Change?.Invoke(this, new RangeEventArgs(range));
    }

    public event EventHandler<ColumnWidthEventArgs>? ColumnWidthChanged;
    public event EventHandler<RowHeightEventArgs>? RowHeightChanged;
    
}