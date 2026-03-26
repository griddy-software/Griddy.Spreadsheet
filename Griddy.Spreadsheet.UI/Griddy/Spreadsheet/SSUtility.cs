using System.Diagnostics;
using Griddy.Spreadsheet.View;

namespace Griddy.Spreadsheet;

internal class SSUtility
{
    /// <summary>
    /// Returns the cell size in pixels.
    /// </summary>
    /// <param name="worksheet"> The worksheet. </param>
    /// <param name="rowIndex"> The row index. </param>
    /// <param name="columnIndex"> The column index. </param>
    /// <returns></returns>
    public static Size GetCellSize(IWorksheet worksheet, int rowIndex, int columnIndex)
    {
        Debug.Assert(worksheet != null);
        Debug.Assert(rowIndex >= 0);
        Debug.Assert(columnIndex >= 0);
        IRange rowRange = worksheet.Rows[rowIndex];
        double rowHeight = rowRange.RowHeight;
        int rowHeightPixels = UnitConverter.PointsToPixelsInt(rowHeight);
        IRange columnRange = worksheet.Columns[columnIndex];
        double columnWidth = columnRange.ColumnWidth;
        int columnWidthPixels = UnitConverter.PointsToPixelsInt(columnWidth);   
        return new Size(columnWidthPixels, rowHeightPixels);
    }

    public static Size GetRangeCellSize(IWorksheet worksheet, int startRowIndex, int startColumnIndex, int endRowIndex,
        int endColumnIndex)
    {
        Debug.Assert(worksheet != null);
        Debug.Assert(endColumnIndex >= startColumnIndex);
        Debug.Assert(endRowIndex >= startRowIndex);
        int cellWidth = 0;
        int cellHeight = 0;
        {
            for (int row = startRowIndex; row <= endRowIndex; row++)
            {
                IRange rowRange = worksheet.Rows[row];
                if (rowRange.Hidden)
                {
                    continue;
                }
                double rowHeight = rowRange.RowHeight;
                int rowHeightPixels = UnitConverter.PointsToPixelsInt(rowHeight);
                cellHeight += rowHeightPixels;
            }
            for (int column = startColumnIndex; column <= endColumnIndex; column++)
            {
                IRange columnRange = worksheet.Columns[column];
                if (columnRange.Hidden)
                {
                    continue;
                }
                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = UnitConverter.PointsToPixelsInt(columnWidth);
                cellWidth += columnWidthPixels;
            }
        }
        return new Size(cellWidth, cellHeight);
    }

    public static Rectangle GetCellDisplayedRectangle(Worksheet worksheet, int rowIndex, int columnIndex)
    {
        // IRowColumnModel rowColumnModel = worksheet.RowColumnModel;
        // SSView.ViewData viewData = worksheet.SSView.VD;
        // int firstVisibleRow = viewData.FirstVisibleRow;
        // int firstVisibleColumn = viewData.FirstVisibleColumn;
        // int rowHeight = rowColumnModel.GetRowHeight(rowIndex);
        // int columnWidth = rowColumnModel.GetColumnWidth(columnIndex);
        throw new NotImplementedException();
    }

    public static Rectangle GetRangeDisplayedRectangle(Worksheet worksheet, int startRowIndex, int startColumnIndex,
        int endRowIndex, int endColumnIndex)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// GetCommand the display point of the cell.
    /// </summary>
    /// <param name="worksheet"></param>
    /// <param name="rowIndex"></param>
    /// <param name="columnIndex"></param>
    /// <returns></returns>
    public static Point GetCellDisplayPoint(IWorksheetView worksheetView, int rowIndex, int columnIndex)
    {
        // int firstVisibleRow = worksheetView.FirstVisibleRow;
        // int firstVisibleColumn = worksheetView.FirstVisibleColumn;
        // IRowColumnModel rowColumnModel = worksheet.RowColumnModel;
        // short colWidth = rowColumnModel.GetColumnWidth(columnIndex);
        // short rowHeight = rowColumnModel.GetRowHeight(rowIndex);
        throw new NotImplementedException();
    }

    /// <summary>
    /// GetCommand the display rectangle of the range.
    /// true : displayed, false : not displayed,
    /// </summary>
    /// <param name="worksheet"></param>
    /// <param name="rowIndex"></param>
    /// <param name="columnIndex"></param>
    /// <returns></returns>
    public static bool IsCellDisplayed(IWorksheetView worksheetView, int rowIndex, int columnIndex)
    {
        Debug.Assert(rowIndex >= 0);
        Debug.Assert(columnIndex >= 0);

        int firstVisibleRow = worksheetView.FirstVisibleRow;
        int firstVisibleColumn = worksheetView.FirstVisibleColumn;
        int lastVisibleRow = worksheetView.LastVisibleRow;
        int lastVisibleColumn = worksheetView.LastVisibleColumn;
        bool isDisplayed = (rowIndex >= firstVisibleRow && rowIndex <= lastVisibleRow) &&
                           (columnIndex >= firstVisibleColumn && columnIndex <= lastVisibleColumn);
        return isDisplayed;
    }

    /// <summary>
    /// Determines if the specified range is displayed.
    /// true : displayed
    /// false : not displayed
    /// </summary>
    /// <param name="worksheetView"></param>
    /// <param name="startRowIndex"></param>
    /// <param name="startColumnIndex"></param>
    /// <param name="endRowIndex"></param>
    /// <param name="endColumnIndex"></param>
    /// <returns></returns>
    public static bool IsRangeDisplayed(IWorksheetView worksheetView, int startRowIndex, int startColumnIndex, int endRowIndex, int endColumnIndex)
    {
        int firstVisibleRow = worksheetView.FirstVisibleRow;
        int lastVisibleRow = worksheetView.LastVisibleRow;
        int firstVisibleColumn = worksheetView.FirstVisibleColumn;
        int lastVisibleColumn = worksheetView.LastVisibleColumn;

        bool isDisplayed = (startRowIndex >= firstVisibleRow && endRowIndex <= lastVisibleRow) &&
                           (startColumnIndex >= firstVisibleColumn && endColumnIndex <= lastVisibleColumn);

        return isDisplayed;
    }

    public static bool IsRowDisplayed(IWorksheetView worksheetView, int rowIndex)
    {
        int firstVisibleRow = worksheetView.FirstVisibleRow;
        int lastVisibleRow = worksheetView.LastVisibleRow;
        return (rowIndex >= firstVisibleRow && rowIndex <= lastVisibleRow);
    }

    public static bool IsColumnDisplayed(IWorksheetView worksheetView, int columnIndex)
    {
        int firstVisibleColumnIndex = worksheetView.FirstVisibleColumn;
        int lastVisibleColumnIndex = worksheetView.LastVisibleColumn;

        return (columnIndex >= firstVisibleColumnIndex && columnIndex <= lastVisibleColumnIndex);
    }

    internal static void CalculateLastVisibleRowColumn(IWorksheetView worksheetView)
    {
        IWorksheet worksheet = worksheetView.Worksheet;
        int lastVisibleRow, lastVisibleColumn;
        {
            int sheetHeight = worksheetView.Height; 
            int y = - worksheetView.FirstVisibleRowScrollTop;
            int firstVisibleRow = worksheetView.FirstVisibleRow;
            for (int row = firstVisibleRow; ; row++)
            {
                IRange rowRange = worksheet.Rows[row];
                if (rowRange.Hidden)
                {
                    continue;
                }

                double rowHeight = rowRange.RowHeight;
                int rowHeightPixels = UnitConverter.PointsToPixelsInt(rowHeight);
                y += rowHeightPixels;
                if (y >= sheetHeight)
                {
                    lastVisibleRow = row;
                    break;
                }
            }
        }
        {
            int sheetWidth = worksheetView.Width;
            int x = -worksheetView.FirstVisibleColumnScrollLeft;
            int firstVisibleColumn = worksheetView.FirstVisibleColumn;
            for (int column = firstVisibleColumn; ; column++)
            {
                IRange columnRange = worksheet.Columns[column];
                if (columnRange.Hidden)
                {
                    continue;
                }

                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = UnitConverter.PointsToPixelsInt(columnWidth);
                x += columnWidthPixels;
                if (x >= sheetWidth)
                {
                    lastVisibleColumn = column;
                    break;
                }
            }
        }
        worksheetView.LastVisibleRow = lastVisibleRow;
        worksheetView.LastVisibleColumn = lastVisibleColumn;
    }
}