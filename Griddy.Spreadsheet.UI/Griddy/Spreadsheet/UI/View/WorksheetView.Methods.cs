using System.Diagnostics;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    private const byte ColumnSizingHotZone = 6;
    private const byte RowSizingHotZone = 5;

    internal int TrackColumnIndex = -1;
    internal int TrackRowIndex = -1;
    internal int TrackMouseX = -1;
    internal int TrackMouseY = -1;
    internal double initialRowHeight = 0; // Initial row height in points
    internal double initialColumnWidth = 0; // Initial column width in character units
    internal int initialMouseX = -1; // Initial mouse X position
    internal int initialMouseY = -1; // Initial mouse Y position

    #region  HitTest
    public HitTestInfo? HitTest(Point point)
    {
        return HitTest(point.X, point.Y);
    }

    public HitTestInfo? HitTest(int localX, int localY)
    {
        LayoutData layout = _layoutData;
        if (!layout.Inside.Contains(localX, localY))
        {
            return null;
        }

        if (layout.TopLeftCorner.Contains(localX, localY))
        {
            return new HitTestInfo { Type = HitTestType.TopLeftCorner };
        }

        if (layout.ColumnHeaders.Contains(localX, localY))
        {
            int? columnIndex = GetColumnIndexFromX(localX);
            if (columnIndex.HasValue)
            {
                GetColumnX(columnIndex.Value, out int? leftX, out int? rightX);
                if (leftX.HasValue && rightX.HasValue)
                {
                    if (localX - leftX <= ColumnSizingHotZone)
                    {
                        return new HitTestInfo
                        {
                            Type = HitTestType.ColumnHeader,
                            TypeInternal = HitTestTypeInternal.ColumnResizeLeft,
                            ColumnIndex = columnIndex.Value
                        };
                    }

                    if (rightX.Value - localX <= ColumnSizingHotZone)
                    {
                        return new HitTestInfo
                        {
                            Type = HitTestType.ColumnHeader,
                            TypeInternal = HitTestTypeInternal.ColumnResizeRight,
                            ColumnIndex = columnIndex.Value
                        };
                    }
                }

                return new HitTestInfo { Type = HitTestType.ColumnHeader, ColumnIndex = columnIndex.Value };
            }
        }

        if (layout.RowHeaders.Contains(localX, localY))
        {
            int? rowIndex = GetRowIndexFromY(localY);
            Debug.Assert(rowIndex.HasValue);
            if (rowIndex.HasValue)
            {
                GetRowY(rowIndex.Value, out int? topY, out int? bottomY);
                if (topY.HasValue && bottomY.HasValue)
                {
                    if (localY - topY <= RowSizingHotZone)
                    {
                        return new HitTestInfo
                        {
                            Type = HitTestType.RowHeader,
                            TypeInternal = HitTestTypeInternal.RowResizeTop,
                            RowIndex = rowIndex.Value
                        };
                    }

                    if (bottomY.Value - localY <= RowSizingHotZone)
                    {
                        return new HitTestInfo
                        {
                            Type = HitTestType.RowHeader,
                            TypeInternal = HitTestTypeInternal.RowResizeBottom,
                            RowIndex = rowIndex.Value
                        };
                    }
                }

                return new HitTestInfo { Type = HitTestType.RowHeader, RowIndex = rowIndex.Value };
            }
            else
            {
                return new HitTestInfo { Type = HitTestType.RowHeader };
            }
        }

        if (layout.Data.Contains(localX, localY))
        {
            int? rowIndex = GetRowIndexFromY(localY);
            int? columnIndex = GetColumnIndexFromX(localX);
            //Debug.Assert(rowIndex.HasValue && columnIndex.HasValue);

            if (rowIndex.HasValue && columnIndex.HasValue)
            {
                return new HitTestInfo()
                {
                    Type = HitTestType.Cell,
                    TypeInternal = HitTestTypeInternal.Cell,
                    RowIndex = rowIndex.Value,
                    ColumnIndex = columnIndex.Value
                };
            }
        }

        return null;
    }
    #endregion

    public int GetRowVisibleTopY(int rowIndex)
    {
        //if rowIndex is not visible, return 0
        if (rowIndex < FirstVisibleRow || rowIndex > LastVisibleRow)
        {
            return 0;
        }
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
        for (int r = FirstVisibleRow; r <= LastVisibleRow; r++)
        {
            if (r == rowIndex)
            {
                break;
            }

            double rowHeight = this.Worksheet.Rows[r].RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            y += rowHeightPixels;
            if (y >= ClientHeight)
            {
                y = Math.Min(y, ClientHeight);
                break;
            }
        }

        return y;
    }

    /// <summary>
    /// get the top y of a rowIndex
    /// </summary>
    /// <param name="rowIndex"></param>
    /// <returns></returns>
    /// <remarks>
    /// if rowIndex is not visible, return null。值可为负
    /// </remarks>
    public void GetRowY(int rowIndex, out int? topY, out int? bottomY)
    {
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
        topY = null;
        bottomY = null;
        for (int r = FirstVisibleRow; r <= LastVisibleRow; r++)
        {
            bool isRowHidden = this.Worksheet.Rows[r].Hidden;
            if (isRowHidden)
            {
                continue;
            }

            double rowHeight = this.Worksheet.Rows[r].RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            if (r == rowIndex)
            {
                topY = y;
                bottomY = y + rowHeightPixels;
                break;
            }

            if (y >= ClientHeight)
            {
                y = Math.Min(y, ClientHeight);
                topY = null;
                bottomY = null;
                break;
            }

            y += rowHeightPixels;
        }
    }

    /// <summary>
    /// get the left x of a columnIndex
    /// </summary>
    /// <param name="worksheet"></param>
    /// <param name="columnIndex"></param>
    /// <param name="leftX"></param>
    /// <param name="rightX"></param>
    public void GetColumnX(int columnIndex, out int? leftX, out int? rightX)
    {
        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        leftX = null;
        rightX = null;
        for (int c = FirstVisibleColumn; c <= LastVisibleColumn; c++)
        {
            bool isColumnHidden = this.Worksheet.Columns[c].Hidden;
            if (isColumnHidden)
            {
                continue;
            }

            double columnWidth = this.Worksheet.Columns[c].ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            if (c == columnIndex)
            {
                leftX = x;
                rightX = x + columnWidthPixels;
                break;
            }

            if (x >= ClientWidth)
            {
                x = Math.Min(x, ClientWidth);
                leftX = null;
                rightX = null;
                break;
            }

            x += columnWidthPixels;
        }
    }

    public int GetRowVisibleBottomY(int rowIndex)
    {
        //if rowIndex is not visible, return 0
        if (rowIndex < FirstVisibleRow || rowIndex > LastVisibleRow)
        {
            return 0;
        }
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;

        for (int r = FirstVisibleRow; r <= LastVisibleRow; r++)
        {
            double rowHeight = Worksheet.Rows[r].RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            y += rowHeightPixels;
            if (r == rowIndex)
            {
                break;
            }

            if (y >= ClientHeight)
            {
                y = Math.Min(y, ClientHeight);
                break;
            }
        }

        return y;
    }

    public int GetColumnVisibleLeftX(int columnIndex)
    {
        //if columnIndex is not visible, return 0
        if (columnIndex < FirstVisibleColumn || columnIndex > LastVisibleColumn)
        {
            return 0;
        }
        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        for (int c = FirstVisibleColumn; c <= LastVisibleColumn; c++)
        {
            if (c == columnIndex)
            {
                break;
            }

            double columnWidth = Worksheet.Columns[c].ColumnWidth;
            int columWidthPixels = ColumnWidthToPixels(columnWidth);
            x += columWidthPixels;
            if (x >= ClientWidth)
            {
                x = Math.Min(x, ClientWidth);
                break;
            }
        }

        return x;
    }

    public int GetColumnVisibleRightX(int columnIndex)
    {
        //if columnIndex is not visible, return 0
        if (columnIndex < FirstVisibleColumn || columnIndex > LastVisibleColumn)
        {
            return 0;
        }
        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        for (int c = FirstVisibleColumn; c <= LastVisibleColumn; c++)
        {
            double columnWidth = this.Worksheet.Columns[c].ColumnWidth;
            int columWidthPixels = ColumnWidthToPixels(columnWidth);
            x += columWidthPixels;
            if (c == columnIndex)
            {
                break;
            }

            if (x >= ClientWidth)
            {
                x = Math.Min(x, ClientWidth);
                break;
            }
        }

        return x;
    }

    internal int GetMaxVisibleRowIndex(int clientHeight)
    {
        int maxVisibleIndex = 0;
        int y = 0;
        for (int rowIndex = FirstVisibleRow; rowIndex < Worksheet.MaxRowCount; rowIndex++)
        {
            IRange row = Worksheet.Rows[rowIndex];
            if (row.Hidden)
            {
                continue;
            }

            double rowHeight = Worksheet.Rows[rowIndex].RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            y += rowHeightPixels;

            maxVisibleIndex = Math.Max(maxVisibleIndex, rowIndex);
            if (y >= clientHeight)
            {
                break;
            }
        }

        return maxVisibleIndex;
    }

    /// <summary>
    /// GetCommand rowIndex index from x coordinate.
    /// </summary>
    /// <param name="x">The x coordinate. </param>
    /// <returns>The columnIndex index if found, otherwise null.</returns>
    private int? GetColumnIndexFromX(int x)
    {
        Rectangle data = _layoutData.Data;
        Debug.Assert(x >= data.X && x < data.Right, "x must be data the horizontal bounds of _layoutData.Data");
        int? column = null;
        int firstVisibleColumn = FirstVisibleColumn;
        int columnIndex = firstVisibleColumn;
        int cx = data.X;
        if (x < data.X || x > data.Right)
        {
            return column;
        }

        column = columnIndex;
        while (true)
        {
            IRange columnRange = Worksheet.Columns[columnIndex];
            if (!columnRange.Hidden)
            {
                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                cx += columnWidthPixels;
                if (cx >= x)
                {
                    column = columnIndex;
                    break;
                }
            }

            columnIndex++;
        }

        return column;
    }

    /// <summary>
    /// GetCommand rowIndex index from y coordinate.
    /// </summary>
    /// <param name="y"></param>
    /// <returns>The rowIndex index if found, otherwise null.</returns>
    private int? GetRowIndexFromY(int y)
    {
        Rectangle data = _layoutData.Data;
        Debug.Assert(y >= data.Y - 1 && y < data.Bottom, "y must be data the vertical bounds of the data area.");

        int? row = null;
        int firstVisibleRow = FirstVisibleRow;
        int rowIndex = firstVisibleRow;
        int cy = data.Y;
        if (y < data.Y || y > data.Bottom)
        {
            return row;
        }

        row = rowIndex;

        while (true)
        {
            IRange rowRange = Worksheet.Rows[rowIndex];
            if (!rowRange.Hidden)
            {
                double rowHeight = rowRange.RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                cy += rowHeightPixels;
                if (cy >= y)
                {
                    row = rowIndex;
                    break;
                }
            }
            if (rowIndex >= Worksheet.MaxRowCount) { return null; }

            rowIndex++;
        }

        return row;
    }

    public Rectangle GetVisibleBounds(IRange range)
    {
        int startRowIndex = range.StartRow;
        int endRowIndex = range.EndRow;
        int startColumnIndex = range.StartColumn;
        int endColumnIndex = range.EndColumn;

        int newStartRowIndex = Math.Max(startRowIndex, FirstVisibleRow);
        int newEndRowIndex = Math.Min(endRowIndex, LastVisibleRow);
        int newStartColumnIndex = Math.Max(startColumnIndex, FirstVisibleColumn);
        int newEndColumnIndex = Math.Min(endColumnIndex, LastVisibleColumn);

        int x = GetColumnVisibleLeftX(newStartColumnIndex);
        int y = GetRowVisibleTopY(newStartRowIndex);
        int x1 = GetColumnVisibleRightX(newEndColumnIndex);
        int y1 = GetRowVisibleBottomY(newEndRowIndex);
        return new Rectangle(x, y, x1 - x, y1 - y);
    }


    public int GetRowRelativeToViewTopY(int rowIndex)
    {
        int y = 0;
        Debug.Assert(rowIndex >= 1 && rowIndex <= Worksheet.MaxRowCount, "rowIndex must be between 1 and Worksheet.MaxRowCount.");
        if (rowIndex < FirstVisibleRow)
        {
            y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
            for (int r = FirstVisibleRow; ; r--)
            {
                IRange row = Worksheet.Rows[r];
                if (!row.Hidden)
                {
                    double rowHeight = row.RowHeight;
                    int rowHeightPixels = RowHeightToPixels(rowHeight);
                    y -= rowHeightPixels;
                }

                if (r == rowIndex)
                {
                    break;
                }
            }
        }
        else if (rowIndex > LastVisibleRow)
        {
            y = -LastVisibleRowScrollBottom + _layoutData.ColumnHeaders.Height;
            for (int r = LastVisibleRow; ; r++)
            {
                IRange row = Worksheet.Rows[r];
                if (!row.Hidden)
                {
                    double rowHeight = row.RowHeight;
                    int rowHeightPixels = RowHeightToPixels(rowHeight);
                    y += rowHeightPixels;
                }
                if (r == rowIndex)
                {
                    break;
                }
            }
        }
        else
        {
            y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
            for (int r = FirstVisibleRow; r <= LastVisibleRow; r++)
            {
                IRange row = Worksheet.Rows[r];
                if (r == rowIndex)
                {
                    break;
                }
                if (!row.Hidden)
                {
                    double rowHeight = row.RowHeight;
                    int rowHeightPixels = RowHeightToPixels(rowHeight);
                    y += rowHeightPixels;
                }
                
            }
        }

        return y;
    }

    public int GetColumnRelativeToViewLeftX(int columnIndex)
    {
        int x = 0;
        Debug.Assert(columnIndex >= 1 && columnIndex <= Worksheet.MaxColumnCount, "columnIndex must be between 1 and Worksheet.MaxColumnCount.");
        if (columnIndex < FirstVisibleColumn)
        {
            x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            for (int c = FirstVisibleColumn; ; c--)
            {
                if (c == columnIndex)
                {
                    break;
                }

                IRange column = Worksheet.Columns[c];
                if (!column.Hidden)
                {
                    double columnWidth = column.ColumnWidth;
                    int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                    x -= columnWidthPixels;
                }
            }
        }
        else if (columnIndex > LastVisibleColumn)
        {
            x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            for (int c = FirstVisibleColumn; ; c++)
            {
                if (c == columnIndex)
                {
                    break;
                }

                IRange column = Worksheet.Columns[c];
                if (!column.Hidden)
                {
                    double columnWidth = column.ColumnWidth;
                    int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                    x += columnWidthPixels;
                }
            }
        }
        else
        {
            x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            for (int c = FirstVisibleColumn; c <= LastVisibleColumn; c++)
            {
                if (c == columnIndex)
                {
                    break;
                }

                IRange column = Worksheet.Columns[c];
                if (!column.Hidden)
                {
                    double columnWidth = column.ColumnWidth;
                    int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                    x += columnWidthPixels;
                }
            }
        }
        return x;
    }

    public Rectangle GetRelativeBounds(IRange range)
    {
        int startRowIndex = range.StartRow;
        int endRowIndex = range.EndRow;
        int startColumnIndex = range.StartColumn;
        int endColumnIndex = range.EndColumn;
        int x = GetColumnRelativeToViewLeftX(startColumnIndex);
        int y = GetRowRelativeToViewTopY(startRowIndex);
        int widthPixels = GetColumnsWidthPixels(startColumnIndex, endColumnIndex);
        int heightPixels = GetRowsHeightPixels(startRowIndex, endRowIndex);
        return new Rectangle(x, y, widthPixels, heightPixels);
    }

    #region display percentage

    /// <summary>
    /// 计算行显示宽度占行总宽度的百分比。
    /// </summary>
    /// <param name="rowIndex"></param>
    ///	<returns>0: 不显示 1: 显示 0.5: 半显示</returns>
    ///	<remarks>不显示原因：a. 没有视图范围内 b. 行隐藏</remarks>
    internal float CalculateRowDisplayWidthPercentage(int rowIndex)
    {
        IRange rowRange = Worksheet.Rows[rowIndex];
        if (rowRange.Hidden)
        {
            return 0;
        }

        if (rowIndex < FirstVisibleRow || rowIndex > LastVisibleRow)
        {
            return 0;
        }

        if (rowIndex > FirstVisibleRow && rowIndex < LastVisibleRow)
        {
            return 1;
        }

        if (rowIndex == FirstVisibleRow)
        {
            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            return ((float)rowHeightPixels - FirstVisibleRowScrollTop) / rowHeightPixels;
        }

        if (rowIndex == LastVisibleRow)
        {
            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            return ((float)rowHeightPixels - LastVisibleRowScrollBottom) / rowHeightPixels;
        }

        // 不会走到这里
        Debug.Assert(false);
        return 1;
    }

    /// <summary>
    /// 计算列显示宽度占列总宽度的百分比。
    /// <param name="columnIndex"></param>
    /// <returns>0: 不显示 1: 显示 0.5: 半显示</returns>
    /// </summary>
    internal float CalcColumnDisplayWidthPercentage(int columnIndex)
    {
        IRange columnRange = Worksheet.Columns[columnIndex];
        if (columnRange.Hidden)
        {
            return 0;
        }

        if (columnIndex < FirstVisibleColumn || columnIndex > LastVisibleColumn)
        {
            return 0;
        }

        if (columnIndex > FirstVisibleColumn && columnIndex < LastVisibleColumn)
        {
            return 1;
        }

        if (columnIndex == FirstVisibleColumn)
        {
            double columnWidth = columnRange.ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            return ((float)columnWidthPixels - FirstVisibleColumnScrollLeft) / columnWidthPixels;
        }

        if (columnIndex == LastVisibleColumn)
        {
            double columnWidth = columnRange.ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            return ((float)columnWidthPixels - LastVisibleColumnScrollRight) / columnWidthPixels;
        }

        // 不会走到这里
        Debug.Assert(false);
        return 1;
    }

    /// <summary>
    /// 计算单元格显示面积占总面积的百分比。
    /// calculate the percentage of the cell area that is displayed.
    /// </summary>
    /// <param name="rowIndex"></param>
    /// <param name="columnIndex"></param>
    /// <returns></returns>
    internal float CalcCellDisplayPercentage(int rowIndex, int columnIndex)
    {
        float rowDisplayWidthPercentage = CalculateRowDisplayWidthPercentage(rowIndex);
        float columnDisplayWidthPercentage = CalcColumnDisplayWidthPercentage(columnIndex);


        return rowDisplayWidthPercentage * columnDisplayWidthPercentage;
    }

    #endregion

    #region Positon in View

    /// <summary>
    /// 获取行在视图的位置。
    /// <param name="rowIndex">行索引</param>
    /// <returns>0: 视图中，1: 视图右边，-1：视图左边</returns>
    /// </summary>
    internal int GetRowPositionInView(int rowIndex, out float rowDisplayWidthPercentage)
    {
        if (rowIndex < FirstVisibleRow)
        {
            rowDisplayWidthPercentage = 0;
            return -1;
        }

        if (rowIndex > LastVisibleRow)
        {
            rowDisplayWidthPercentage = 0;
            return 1;
        }

        rowDisplayWidthPercentage = CalculateRowDisplayWidthPercentage(rowIndex);
        return 0;
    }

    /// <summary>
    /// 获取列在视图的位置。
    /// <param name="columnIndex">列索引</param>
    /// <returns>0: 视图中，1: 视图右边，-1：视图左边</returns>
    /// </summary>
    internal int GetColumnPositionInView(int columnIndex, out float columnDisplayWidthPercentage)
    {
        if (columnIndex < FirstVisibleColumn)
        {
            columnDisplayWidthPercentage = 0;
            return -1;
        }

        if (columnIndex > LastVisibleColumn)
        {
            columnDisplayWidthPercentage = 0;
            return 1;
        }

        columnDisplayWidthPercentage = CalcColumnDisplayWidthPercentage(columnIndex);
        return 0;
    }

    #endregion

    #region Scroll

    public void ScrollSmooth()
    {
    }

    public void ScrollUp()
    {
        FirstVisibleRowScrollTop = 0;
        if (FirstVisibleRow > 1)
        {
            FirstVisibleRow--;
            ComputeLayoutData();
            RefreshView();
        }
    }

    public void ScrollDown()
    {
        FirstVisibleRowScrollTop = 0;
        ComputeLayoutData();
        int maxFirst = GetMaxFirstVisibleRowForFullLastRowVisible();
        if (FirstVisibleRow >= maxFirst)
            return;

        FirstVisibleRow++;
        RefreshView();
    }

    public void ScrollLeft()
    {
        FirstVisibleColumnScrollLeft = 0;
        if (FirstVisibleColumn > 1)
        {
            FirstVisibleColumn--;
            ComputeLayoutData();
            RefreshView();
        }
    }

    public void ScrollRight()
    {
        FirstVisibleColumnScrollLeft = 0;
        if (FirstVisibleColumn < Worksheet.MaxColumnCount)
        {
            FirstVisibleColumn++;
            ComputeLayoutData();
            RefreshView();
        }
    }

    #endregion

    /// <summary>
    /// Pixel height between column header bottom and client bottom (grid body).
    /// </summary>
    private int GetRowViewportHeightPixels()
    {
        int h = ClientHeight - _layoutData.ColumnHeaders.Height;
        return Math.Max(0, h);
    }

    private int SumRowHeightsPixels(int startRow, int endRow)
    {
        int sum = 0;
        for (int row = startRow; row <= endRow; row++)
        {
            if (Worksheet.Rows[row].Hidden)
                continue;
            int h = RowHeightToPixels(Worksheet.Rows[row].RowHeight);
            if (h <= 0)
                continue;
            sum += h;
        }

        return sum;
    }

    /// <summary>
    /// Largest first visible row index such that rows from that row through MaxRowCount fit in the viewport
    /// (last row fully visible at the bottom). If the last row alone is taller than the viewport, returns MaxRowCount.
    /// </summary>
    internal int GetMaxFirstVisibleRowForFullLastRowVisible()
    {
        int available = GetRowViewportHeightPixels();
        if (available <= 0)
            return Worksheet.MaxRowCount;

        for (int f = Worksheet.MaxRowCount; f >= 1; f--)
        {
            int sum = SumRowHeightsPixels(f, Worksheet.MaxRowCount);
            if (sum <= available)
                return f;
        }

        return Worksheet.MaxRowCount;
    }

    public void ScrollIntoView(int rowIndex, int columnIndex)
    {
        if (!(rowIndex > 0 && rowIndex <= Worksheet.MaxRowCount))
        {
            return;
        }

        if (!(columnIndex > 0 && columnIndex <= Worksheet.MaxColumnCount))
        {
            return;
        }
    }
    public void ScrollColumnIntoView(int columnIndex)
    {
        int activeColumnIndex = WorksheetImpl.ActiveColumnIndex;
        ScrollToColumn(columnIndex, activeColumnIndex > columnIndex ? 1 : -1);
    }
    public void ScrollRowIntoView(int rowIndex)
    {
        int activeRowIndex = WorksheetImpl.ActiveRowIndex;
        ScrollToRow(rowIndex, activeRowIndex > rowIndex ? 1 : -1);
    }

    /// <summary>
    /// 如果此行隐藏，则显示紧挨着的第一个不隐藏的行。
    /// scroll to rowIndex, if rowIndex is not in view
    /// </summary>
    /// <param name="rowIndex"></param
    /// <param name="direction"> -1：向上滚动 1 ：向下滚动 </param>
    /// <returns>true：需要滚动 false：不需要滚动</returns>
    public void ScrollToRow(int rowIndex, int direction)
    {
        GetRowPositionInView(rowIndex, out float rowDisplayWidthPercentage);
        //100% 显示，不滚动
        if (rowDisplayWidthPercentage.IsApproximatelyEqual(1.0f))
        {
            return;
        }

        IRange rowRange = Worksheet.Rows[rowIndex];
        if (rowRange.Hidden)
        {
            rowIndex = FindFirstVisibleRowIndex(rowIndex, direction);
        }

        //int rowTopPixels = UnitConverter.PointsToPixelsInt(rowRange.Top);
        ScrollToRow(rowIndex, direction, 0);
    }


    /// <summary>
    /// 如果此列隐藏，则显示紧挨着的第一个不隐藏的列。
    /// scroll to columnIndex, if columnIndex is not in view
    /// 
    /// <param name="columnIndex"></param>
    /// <param name="direction"> -1：向左滚动 1 ：向右滚动 </param>
    /// </summary>
    public void ScrollToColumn(int columnIndex, int direction)
    {
        Debug.Assert(direction is -1 or 1);
        GetColumnPositionInView(columnIndex, out var columnDisplayWidthPercentage);
        //100% 显示，不滚动

        if (columnDisplayWidthPercentage.IsApproximatelyEqual(1.0f))
        {
            return;
        }

        //如果此列隐藏，则显示紧挨着的第一个不隐藏的列。
        IRange columnRange = Worksheet.Columns[columnIndex];
        if (columnRange.Hidden)
        {
            columnIndex = FindFirstVisibleColumnIndex(columnIndex, direction);
        }

        ScrollToColumn(columnIndex, direction, 0);
    }

    /// <summary>
    /// scroll to rowIndex, if rowIndex is not in view
    /// </summary>
    /// <param name="rowIndex"></param>
    /// <param name="direction">-1：向上滚动 1 ：向下滚动</param>
    /// <param name="space">rowIndex 与视图的距离. 
    /// 如果rowIndex在视图上侧，则rowIndex.Top - sheet.Top = space.
    /// 如果rowIndex在视图下侧，则sheet.Bottom - rowIndex.Bottom = space.
    /// space 取值范围：[0, 默认行宽]
    /// </param>
    internal void ScrollToRow(int rowIndex, int direction, int space)
    {
        Debug.Assert(direction is -1 or 1);
        //计算 rowIndex.Top
        IRange rowRange = Worksheet.Rows[rowIndex];
        double rowHeight = rowRange.RowHeight;
        int rowHeightPixels = RowHeightToPixels(rowHeight);
        int sheetHeight = Height;
        int rowBoundaryDistance;
        if (direction == 1)
        {
            rowBoundaryDistance = sheetHeight - _layoutData.ColumnHeaders.Height - rowHeightPixels - space;
        }
        else
        {
            rowBoundaryDistance = _layoutData.ColumnHeaders.Height + space - rowHeightPixels;
        }

        if (rowBoundaryDistance < 0)
        {
            FirstVisibleRowScrollTop = 0;
            FirstVisibleRow = rowIndex;
        }
        else
        {
            //需要计算FirstVisibleRow 和 FirstVisibleRowScrollTop
            CalcVisibleRowScroll(rowIndex, rowBoundaryDistance, out var firstVisibleRow,
                out var firstVisibleRowScrollTop);
            FirstVisibleRow = firstVisibleRow;
            FirstVisibleRowScrollTop = firstVisibleRowScrollTop;
        }
    }

    /// <summary>
    /// scroll to rowIndex, if rowIndex is not in view
    /// </summary>
    /// <param name="columnIndex"> 列索引 </param>
    /// <param name="direction"> -1：向左滚动 1 ：向右滚动 </param>
    /// <param name="space"> </param>
    /// columnIndex 与视图边界的距离
    /// 如果columnIndex在视图左侧，则columnIndex.Left - sheet.Left = space.
    /// 如果columnIndex在视图右侧，则sheet.Right - columnIndex.Right = space.
    /// space 取值范围：[0, 默认列宽]
    // </param>
    internal void ScrollToColumn(int columnIndex, int direction, int space = 0)
    {
        Debug.Assert(direction is -1 or 1);
        //计算 columnIndex.Left
        IRange columnRange = Worksheet.Columns[columnIndex];
        double columnWidth = columnRange.ColumnWidth;
        int columnWidthPixels = ColumnWidthToPixels(columnWidth);
        int sheetWidth = Width;
        // 列的左侧距离边界的距离。有可能是左边界，也有可能是右边界。由 'direction' 决定。
        // the distance of columnIndex.Left to the boundary. It can be the left boundary or the right boundary. It is determined by 'direction'.
        int columnBoundaryDistance;

        if (direction == 1)
        {
            columnBoundaryDistance = sheetWidth - _layoutData.RowHeaders.Width - columnWidthPixels - space;
        }
        else
        {
            columnBoundaryDistance = _layoutData.RowHeaders.Width + space - columnWidthPixels;
        }

        if (columnBoundaryDistance < 0)
        {
            FirstVisibleColumnScrollLeft = 0;
            FirstVisibleColumn = columnIndex;
        }
        else
        {
            //需要计算FirstVisibleColumn 和 FirstVisibleColumnScrollLeft
            CalcVisibleColumnScroll(columnIndex, columnBoundaryDistance, out var firstVisibleColumn,
                out var firstVisibleColumnScrollLeft);
            FirstVisibleColumn = firstVisibleColumn;
            FirstVisibleColumnScrollLeft = firstVisibleColumnScrollLeft;
        }
    }

    /// <summary>
    /// 计算视图中第一个可见行的索引以及其滚动偏移量。
    /// </summary>
    /// <param name="rowIndex">行索引</param>
    /// <param name="rowTop">行的顶部位置</param>
    /// <param name="firstVisibleRow"></param>
    /// <param name="firstVisibleRowScrollTop"></param>
    internal void CalcVisibleRowScroll(int rowIndex, int rowTop, out int firstVisibleRow,
        out int firstVisibleRowScrollTop)
    {
        while (true)
        {
            //获取前面的行
            rowIndex--;
            if (rowIndex < 1)
            {
                firstVisibleRow = 1;
                firstVisibleRowScrollTop = 0;
                break;
            }

            IRange rowRange = Worksheet.Rows[rowIndex];
            if (rowRange.Hidden)
            {
                continue;
            }

            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            rowTop -= rowHeightPixels;
            if (rowTop > 0) continue;
            firstVisibleRow = rowIndex;
            firstVisibleRowScrollTop = Math.Abs(rowTop);

            Debug.Assert(firstVisibleRowScrollTop >= 0);
            return;
        }
    }

    /// <summary>
    /// 计算视图中第一个可见列的索引以及其滚动偏移量。
    /// </summary>
    /// <param name="columnIndex"></param>
    /// <param name="columnLeft"></param>
    /// <param name="firstVisibleColumn"></param>
    /// <param name="firstVisibleColumnScrollLeft"></param>
    internal void CalcVisibleColumnScroll(int columnIndex, int columnLeft, out int firstVisibleColumn,
        out int firstVisibleColumnScrollLeft)
    {
        while (true)
        {
            columnIndex--;
            if (columnIndex < 1)
            {
                firstVisibleColumn = 1;
                firstVisibleColumnScrollLeft = 0;
                break;
            }

            IRange columnRange = Worksheet.Columns[columnIndex];
            if (columnRange.Hidden)
            {
                continue;
            }

            double columnWidth = columnRange.ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            columnLeft -= columnWidthPixels;
            if (columnLeft > 0) continue;
            firstVisibleColumn = columnIndex;
            firstVisibleColumnScrollLeft = Math.Abs(columnLeft);

            Debug.Assert(firstVisibleColumnScrollLeft >= 0);
            return;
        }
    }

    /// <summary>
    /// 根据给定的行索引和方向查找第一个可见行的索引。
    /// </summary>
    /// <param name="rowIndex">起始行的索引。</param>
    /// <param name="direction">查找的方向，-1 表示向上查找，1 表示向下查找。</param>
    /// <param name="include">是否包含当前行</param>
    /// <returns>第一个可见行的索引。如果未找到，则返回 -1。</returns>
    internal int FindFirstVisibleRowIndex(int rowIndex, int direction, bool include = false)
    {
        Debug.Assert(direction is -1 or 1);
        // 从起始行开始查找
        int currentIndex = rowIndex;

        if (!include)
        {
            currentIndex += direction;
        }

        // 循环查找
        while (currentIndex >= 1 && currentIndex <= Worksheet.MaxRowCount)
        {
            IRange rowRange = Worksheet.Rows[currentIndex];
            // 如果当前行可见，则返回其索引
            if (!rowRange.Hidden)
            {
                return currentIndex;
            }

            // 继续向前或向后查找
            currentIndex += direction;
        }

        // 如果未找到可见行，则返回 -1
        return -1;
    }

    ///<summary>
    /// 根据给定的列索引和方向查找第一个可见列的索引。
    /// </summary>
    /// <param name="columnIndex">起始列的索引。</param>
    /// <param name="direction">查找的方向，-1 表示向左查找，1 表示向右查找。</param>
    /// <param name="include">是否包含当前列</param>
    /// <returns>第一个可见列的索引。如果未找到，则返回 -1。</returns>
    /// <remarks>
    /// 此方法用于查找给定列索引处的第一个可见列。它从起始列开始，根据指定的方向向前或向后查找，直到找到第一个可见列或达到边界。
    /// </remarks>
    internal int FindFirstVisibleColumnIndex(int columnIndex, int direction, bool include = false)
    {
        Debug.Assert(direction is -1 or 1);
        // 从起始列开始查找
        int currentIndex = columnIndex;
        if (!include)
        {
            currentIndex += direction;
        }

        // 循环查找
        while (currentIndex >= 1 && currentIndex <= Worksheet.MaxColumnCount)
        {
            IRange columnRange = Worksheet.Columns[currentIndex];
            // 如果当前列可见，则返回其索引
            if (!columnRange.Hidden)
            {
                return currentIndex;
            }

            currentIndex += direction;
        }

        // 如果未找到可见列，则返回 -1
        return -1;
    }

    #region previous next row column

    /// <summary>
    /// get previous row index
    /// </summary>
    /// <param name="rowIndex"></param>
    /// <returns></returns>
    internal int? GetPreviousRow(int rowIndex)
    {
        Debug.Assert(rowIndex > 0 && rowIndex <= this.Worksheet.MaxRowCount);
        while (true)
        {
            rowIndex--;
            if (rowIndex < 1)
            {
                break;
            }

            IRange rowRange = this.Worksheet.Rows[rowIndex];
            if (!rowRange.Hidden)
            {
                return rowIndex;
            }
        }

        return null;
    }

    /// <summary>
    /// get next visible row index
    /// </summary>
    /// <param name="rowIndex"></param>
    internal int? GetPreviousVisibleRow(int rowIndex)
    {
        Debug.Assert(rowIndex > 0 && rowIndex <= Worksheet.MaxRowCount);
        while (true)
        {
            rowIndex--;
            if (rowIndex < 1)
            {
                break;
            }

            IRange rowRange = Worksheet.Rows[rowIndex];
            if (!rowRange.Hidden)
            {
                return rowIndex;
            }
        }

        return null;
    }

    /// <summary>
    /// get previous visible column index
    /// </summary>
    /// <param name="columnIndex"></param>
    /// <returns></returns>
    internal int? GetPreviousVisibleColumn(int columnIndex)
    {
        Debug.Assert(columnIndex > 0 && columnIndex <= Worksheet.MaxColumnCount);
        while (true)
        {
            columnIndex--;
            if (columnIndex < 1)
            {
                break;
            }

            IRange columnRange = Worksheet.Columns[columnIndex];
            if (!columnRange.Hidden)
            {
                return columnIndex;
            }
        }

        return null;
    }

    /// <summary>
    /// get next visible row index 
    /// </summary>
    /// <param name="rowIndex"></param>
    /// <returns> null: has no next visible row </returns>
    internal int? GetNextVisibleRow(int rowIndex)
    {
        Debug.Assert(rowIndex > 0 && rowIndex <= Worksheet.MaxRowCount);
        while (true)
        {
            rowIndex++;
            if (rowIndex > Worksheet.MaxRowCount)
            {
                break;
            }

            IRange rowRange = Worksheet.Rows[rowIndex];
            if (!rowRange.Hidden)
            {
                return rowIndex;
            }
        }

        return null;
    }

    /// <summary>
    /// get next visible column index
    /// </summary>
    /// <param name="columnIndex"></param>
    /// <returns> null: has no next visible column </returns>
    internal int? GetNextVisibleColumn(int columnIndex)
    {
        Debug.Assert(columnIndex > 0 && columnIndex <= Worksheet.MaxColumnCount);
        while (true)
        {
            columnIndex++;
            if (columnIndex > Worksheet.MaxColumnCount)
            {
                break;
            }

            IRange columnRange = Worksheet.Columns[columnIndex];
            if (!columnRange.Hidden)
            {
                return columnIndex;
            }
        }

        return null;
    }

    #endregion

    public void RefreshView()
    {
        HostControl.Refresh();
    }
}