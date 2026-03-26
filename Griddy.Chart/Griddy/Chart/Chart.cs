using Griddy.Spreadsheet;

namespace Griddy.Chart;

public class Chart
{
    /// <summary>
    /// 对齐 Excel VBA 的 Chart.ChartType。
    /// </summary>
    public XlChartType ChartType { get; set; } = XlChartType.xlColumnClustered;

    /// <summary>
    /// 对齐 Excel VBA 的 Chart.HasTitle。
    /// </summary>
    public bool HasTitle { get; set; }

    /// <summary>
    /// 对齐 Excel VBA 的 Chart.ChartTitle。
    /// </summary>
    public ChartTitle ChartTitle { get; }

    /// <summary>
    /// 兼容旧命名：Title 等价于 ChartTitle。
    /// </summary>
    public ChartTitle Title => ChartTitle;

    /// <summary>
    /// Aligns with Excel VBA Chart.SeriesCollection.
    /// </summary>
    public SeriesCollection SeriesCollection { get; } = new();

    /// <summary>
    /// Aligns with Excel VBA Chart.SetSourceData.
    /// Stores the source and rebuilds <see cref="SeriesCollection"/>.
    /// </summary>
    public void SetSourceData(IRange source, XlRowCol plotBy = XlRowCol.xlColumns)
    {
        ArgumentNullException.ThrowIfNull(source);

        SourceData = source;
        PlotBy = plotBy;

        BuildSeriesFromRange(source, plotBy);
    }

    /// <summary>
    /// The last range passed into <see cref="SetSourceData"/>.
    /// </summary>
    public IRange? SourceData { get; private set; }

    /// <summary>
    /// The last plot orientation passed into <see cref="SetSourceData"/>.
    /// </summary>
    public XlRowCol PlotBy { get; private set; } = XlRowCol.xlColumns;

    public Chart()
    {
        // Excel 中 HasTitle 默认通常为 false（直到显式设置），这里也保持保守默认。
        HasTitle = false;
        ChartTitle = new ChartTitle();
    }

    private void BuildSeriesFromRange(IRange source, XlRowCol plotBy)
    {
        SeriesCollection.Clear();

        if (source.RowCount <= 0 || source.ColumnCount <= 0)
            return;

        int sr = source.StartRow;
        int sc = source.StartColumn;
        int er = source.EndRow;
        int ec = source.EndColumn;

        // Heuristics for typical table layout:
        // - when plot by columns: first row is series names, first column is categories
        // - when plot by rows: first column is series names, first row is categories
        bool hasHeader = plotBy == XlRowCol.xlColumns
            ? LooksLikeHeaderRow(source, sr, sc, ec)
            : LooksLikeHeaderColumn(source, sc, sr, er);

        if (plotBy == XlRowCol.xlColumns)
        {
            // Categories in first column (excluding header row if present).
            int dataStartRow = hasHeader ? sr + 1 : sr;
            if (dataStartRow > er)
                return;

            var categories = new List<object?>(capacity: er - dataStartRow + 1);
            for (int r = dataStartRow; r <= er; r++)
                categories.Add(source[r, sc].Value);

            // Values in remaining columns.
            int seriesStartCol = sc + 1;
            if (seriesStartCol > ec)
                return;

            int seriesIndex = 1;
            for (int c = seriesStartCol; c <= ec; c++, seriesIndex++)
            {
                string name = hasHeader ? (source[sr, c].Text ?? source[sr, c].Value?.ToString() ?? string.Empty) : $"Series{seriesIndex}";
                var values = new List<object?>(capacity: categories.Count);
                for (int r = dataStartRow; r <= er; r++)
                    values.Add(source[r, c].Value);

                SeriesCollection.Add(new Series
                {
                    Name = name,
                    XValues = categories,
                    Values = values,
                    SourceRange = source[dataStartRow, c, er, c]
                });
            }

            return;
        }

        // plotBy rows
        {
            int dataStartCol = hasHeader ? sc + 1 : sc;
            if (dataStartCol > ec)
                return;

            var categories = new List<object?>(capacity: ec - dataStartCol + 1);
            for (int c = dataStartCol; c <= ec; c++)
                categories.Add(source[sr, c].Value);

            int seriesStartRow = sr + 1;
            if (seriesStartRow > er)
                return;

            int seriesIndex = 1;
            for (int r = seriesStartRow; r <= er; r++, seriesIndex++)
            {
                string name = hasHeader ? (source[r, sc].Text ?? source[r, sc].Value?.ToString() ?? string.Empty) : $"Series{seriesIndex}";
                var values = new List<object?>(capacity: categories.Count);
                for (int c = dataStartCol; c <= ec; c++)
                    values.Add(source[r, c].Value);

                SeriesCollection.Add(new Series
                {
                    Name = name,
                    XValues = categories,
                    Values = values,
                    SourceRange = source[r, dataStartCol, r, ec]
                });
            }
        }
    }

    private static bool LooksLikeHeaderRow(IRange source, int headerRow, int startCol, int endCol)
    {
        // Need at least 2 rows to infer header.
        if (source.RowCount < 2)
            return false;

        // Treat first column as categories; look at remaining columns.
        int firstDataRow = headerRow + 1;
        if (firstDataRow > source.EndRow)
            return false;

        bool allTextish = true;
        bool anyNonEmpty = false;
        for (int c = startCol + 1; c <= endCol; c++)
        {
            object? v = source[headerRow, c].Value;
            if (v is null) continue;
            anyNonEmpty = true;
            if (TryToDouble(v, out _))
            {
                allTextish = false;
                break;
            }
        }

        if (!anyNonEmpty || !allTextish)
            return false;

        // Next row should look numeric-ish in at least one cell.
        for (int c = startCol + 1; c <= endCol; c++)
        {
            object? v = source[firstDataRow, c].Value;
            if (v is null) continue;
            if (TryToDouble(v, out _))
                return true;
        }

        return false;
    }

    private static bool LooksLikeHeaderColumn(IRange source, int headerCol, int startRow, int endRow)
    {
        if (source.ColumnCount < 2)
            return false;

        int firstDataCol = headerCol + 1;
        if (firstDataCol > source.EndColumn)
            return false;

        // Header column should be text-ish; next column should contain some numeric.
        bool anyName = false;
        bool anyNumeric = false;

        for (int r = startRow + 1; r <= endRow; r++)
        {
            object? name = source[r, headerCol].Value;
            if (name is not null)
                anyName = true;

            object? v = source[r, firstDataCol].Value;
            if (v is not null && TryToDouble(v, out _))
                anyNumeric = true;

            if (anyName && anyNumeric)
                return true;
        }

        return false;
    }

    private static bool TryToDouble(object value, out double result)
    {
        switch (value)
        {
            case double d:
                result = d;
                return true;
            case float f:
                result = f;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            case string str:
                return double.TryParse(str, out result);
            default:
                result = 0;
                return false;
        }
    }
}