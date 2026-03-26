using RowHeightChangedEventArgs = Griddy.Spreadsheet.RowHeightEventArgs;
using ColumnWidthChangedEventArgs = Griddy.Spreadsheet.ColumnWidthEventArgs;
using ZoomChangedEventArgs = Griddy.Spreadsheet.ZoomEventArgs;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    /// <summary>prefix[r] = sum of view pixels for visible rows 1..r (hidden rows contribute 0). prefix[0] = 0.</summary>
    private int[]? _rowHeightPrefixPixels;

    /// <summary>prefix[c] = sum of view pixels for visible columns 1..c (hidden columns contribute 0). prefix[0] = 0.</summary>
    private int[]? _columnWidthPrefixPixels;

    /// <summary>Cached total height in view pixels for rows 1..MaxRowCount (same as row prefix at MaxRowCount).</summary>
    internal int TotalRowsHeightPixels { get; private set; }

    /// <summary>Cached total width in view pixels for columns 1..MaxColumnCount (same as column prefix at MaxColumnCount).</summary>
    internal int TotalColumnsWidthPixels { get; private set; }

    private EventHandler<RowHeightChangedEventArgs>? _dimensionCacheRowHeightHandler;
    private EventHandler<ColumnWidthChangedEventArgs>? _dimensionCacheColumnWidthHandler;
    private EventHandler<ZoomChangedEventArgs>? _dimensionCacheZoomHandler;
    private EventHandler? _dimensionCacheLayoutMetricsHandler;

    private void AttachDimensionPixelCacheHandlers()
    {
        _dimensionCacheRowHeightHandler = OnWorksheetRowHeightChangedForDimensionCaches;
        _dimensionCacheColumnWidthHandler = OnWorksheetColumnWidthChangedForDimensionCaches;
        _dimensionCacheZoomHandler = (_, _) => RebuildDimensionPixelCachesAfterDpiOrZoom();
        _dimensionCacheLayoutMetricsHandler = (_, _) => RebuildDimensionPixelCachesFull();

        Worksheet.RowHeightChanged += _dimensionCacheRowHeightHandler;
        Worksheet.ColumnWidthChanged += _dimensionCacheColumnWidthHandler;
        Worksheet.ZoomChanged += _dimensionCacheZoomHandler;
        WorksheetImpl.SheetLayoutMetricsInvalidated += _dimensionCacheLayoutMetricsHandler;
    }

    /// <summary>Unsubscribe from <see cref="Worksheet"/> layout events (call before releasing the view).</summary>
    internal void DetachDimensionPixelCacheHandlers()
    {
        if (_dimensionCacheRowHeightHandler is not null)
        {
            Worksheet.RowHeightChanged -= _dimensionCacheRowHeightHandler;
            _dimensionCacheRowHeightHandler = null;
        }

        if (_dimensionCacheColumnWidthHandler is not null)
        {
            Worksheet.ColumnWidthChanged -= _dimensionCacheColumnWidthHandler;
            _dimensionCacheColumnWidthHandler = null;
        }

        if (_dimensionCacheZoomHandler is not null)
        {
            Worksheet.ZoomChanged -= _dimensionCacheZoomHandler;
            _dimensionCacheZoomHandler = null;
        }

        if (_dimensionCacheLayoutMetricsHandler is not null)
        {
            WorksheetImpl.SheetLayoutMetricsInvalidated -= _dimensionCacheLayoutMetricsHandler;
            _dimensionCacheLayoutMetricsHandler = null;
        }

        _rowHeightPrefixPixels = null;
        _columnWidthPrefixPixels = null;
        TotalRowsHeightPixels = 0;
        TotalColumnsWidthPixels = 0;
    }

    /// <summary>Rebuild row/column pixel prefix sums when DPI or zoom affects point↔pixel conversion.</summary>
    internal void RebuildDimensionPixelCachesAfterDpiOrZoom()
    {
        if (_rowHeightPrefixPixels is null)
        {
            return;
        }

        RebuildRowHeightPrefixFrom(1);
        RebuildColumnWidthPrefixFrom(1);
    }

    public int GetColumnsWidthPixels(int startColumnIndex, int endColumnIndex)
    {
        EnsureColumnWidthPrefixBuilt();
        int maxC = Worksheet.MaxColumnCount;
        int a = Math.Clamp(startColumnIndex, 1, maxC);
        int b = Math.Clamp(endColumnIndex, 1, maxC);
        if (a > b)
        {
            return 0;
        }

        var p = _columnWidthPrefixPixels!;
        return p[b] - p[a - 1];
    }

    public int GetRowsHeightPixels(int startRowIndex, int endRowIndex)
    {
        EnsureRowHeightPrefixBuilt();
        int maxR = Worksheet.MaxRowCount;
        int a = Math.Clamp(startRowIndex, 1, maxR);
        int b = Math.Clamp(endRowIndex, 1, maxR);
        if (a > b)
        {
            return 0;
        }

        var p = _rowHeightPrefixPixels!;
        return p[b] - p[a - 1];
    }

    private void EnsureRowHeightPrefixBuilt()
    {
        if (_rowHeightPrefixPixels is null)
        {
            RebuildRowHeightPrefixFrom(1);
        }
    }

    private void EnsureColumnWidthPrefixBuilt()
    {
        if (_columnWidthPrefixPixels is null)
        {
            RebuildColumnWidthPrefixFrom(1);
        }
    }

    private void EnsureRowPrefixAllocated()
    {
        int maxR = Worksheet.MaxRowCount;
        if (_rowHeightPrefixPixels is null || _rowHeightPrefixPixels.Length != maxR + 1)
        {
            _rowHeightPrefixPixels = new int[maxR + 1];
        }
    }

    private void EnsureColumnPrefixAllocated()
    {
        int maxC = Worksheet.MaxColumnCount;
        if (_columnWidthPrefixPixels is null || _columnWidthPrefixPixels.Length != maxC + 1)
        {
            _columnWidthPrefixPixels = new int[maxC + 1];
        }
    }

    private void RebuildRowHeightPrefixFrom(int startRow)
    {
        EnsureRowPrefixAllocated();
        var p = _rowHeightPrefixPixels!;
        int maxR = Worksheet.MaxRowCount;
        if (startRow < 1)
        {
            startRow = 1;
        }

        for (int r = startRow; r <= maxR; r++)
        {
            int px = RowHeightPixelsForRow(r);
            p[r] = p[r - 1] + px;
        }

        TotalRowsHeightPixels = p[maxR];
    }

    private void RebuildColumnWidthPrefixFrom(int startColumn)
    {
        EnsureColumnPrefixAllocated();
        var p = _columnWidthPrefixPixels!;
        int maxC = Worksheet.MaxColumnCount;
        if (startColumn < 1)
        {
            startColumn = 1;
        }

        for (int c = startColumn; c <= maxC; c++)
        {
            int px = ColumnWidthPixelsForColumn(c);
            p[c] = p[c - 1] + px;
        }

        TotalColumnsWidthPixels = p[maxC];
    }

    private int RowHeightPixelsForRow(int rowIndex)
    {
        IRange row = Worksheet.Rows[rowIndex];
        return row.Hidden ? 0 : RowHeightToPixels(row.RowHeight);
    }

    private int ColumnWidthPixelsForColumn(int columnIndex)
    {
        IRange column = Worksheet.Columns[columnIndex];
        return column.Hidden ? 0 : ColumnWidthToPixels(column.ColumnWidth);
    }

    private void OnWorksheetRowHeightChangedForDimensionCaches(object? sender, RowHeightChangedEventArgs e)
    {
        if (_rowHeightPrefixPixels is null)
        {
            return;
        }

        RebuildRowHeightPrefixFrom(e.StartRow);
    }

    private void OnWorksheetColumnWidthChangedForDimensionCaches(object? sender, ColumnWidthChangedEventArgs e)
    {
        if (_columnWidthPrefixPixels is null)
        {
            return;
        }

        RebuildColumnWidthPrefixFrom(e.StartColumn);
    }

    private void RebuildDimensionPixelCachesFull()
    {
        if (_rowHeightPrefixPixels is not null)
        {
            RebuildRowHeightPrefixFrom(1);
        }

        if (_columnWidthPrefixPixels is not null)
        {
            RebuildColumnWidthPrefixFrom(1);
        }
    }
}
