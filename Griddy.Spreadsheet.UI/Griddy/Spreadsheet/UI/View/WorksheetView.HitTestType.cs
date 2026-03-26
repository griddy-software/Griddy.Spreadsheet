namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    public enum HitTestType
    {
        None = 0,
        Cell = 1,
        ColumnHeader = 2,
        RowHeader = 3,
        TopLeftCorner = 4,
        HorizontalScrollBar = 5,
        VerticalScrollBar = 6
    }

    public enum HitTestTypeInternal
    {
        None,
        Cell,
        ColumnHeader,
        RowHeader,
        ColumnResizeLeft,
        ColumnResizeRight,
        RowResizeTop,
        RowResizeBottom,
        FirstColumnHeaderLeft,
        TopLeftHeader,
        TopLeftHeaderResizeLeft,
        TopLeftHeaderResizeRight,
        TopLeftHeaderResizeTop,
        TopLeftHeaderResizeBottom,
        ColumnHeadersResizeBottom,
        ColumnHeadersResizeTop,
        RowHeadersResizeRight,
        RowHeadersResizeLeft,
        ColumnHeaderLeft,
        ColumnHeaderRight
    }
}