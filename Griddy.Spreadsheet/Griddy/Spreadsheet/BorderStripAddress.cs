using System.Diagnostics;

namespace Griddy.Spreadsheet;

internal enum BorderStripType : byte
{
    Row,
    Column,
    DiagonalUp,
    DiagonalDown
}

internal class BorderStripAddress
{
    public ulong StartIndex { get; }
    public ulong EndIndex { get; }
    public BorderStripType Type { get; }

    public BorderStripAddress(BorderStripType type, ulong startIndex, ulong endIndex)
    {
        StartIndex = startIndex;
        EndIndex = endIndex;
        Type = type;
    }
}

internal sealed class BorderHelper
{
    public static List<BorderStripAddress> GetBorderStripAddresses(IWorksheet worksheet, IRange range,
        XlBordersIndex bordersIndex)
    {
        List<BorderStripAddress> borderStripAddresses = new();
        switch (bordersIndex)
        {
            case XlBordersIndex.xlEdgeBottom:
                {
                    // For row ranges, use EndRow for bottom border since it's the last row's bottom border
                    // For column ranges, use StartColumn for both start and end since columns span all rows
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.EndRow, range.StartColumn - 1);
                    ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.EndRow, range.EndColumn - 1);
                    // Ensure startIndex <= endIndex
                    if (startIndex > endIndex)
                    {
                        Debug.Assert(false);
                        (startIndex, endIndex) = (endIndex, startIndex);
                    }
                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Row, startIndex, endIndex));
                }
                break;
            case XlBordersIndex.xlEdgeTop:
                {
                    // For row ranges, use StartRow for both start and end since rows span all columns
                    // For column ranges, use StartColumn for both start and end since columns span all rows
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.StartRow - 1, range.StartColumn - 1);
                    ulong endIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.StartRow - 1, range.EndColumn - 1);
                    // Ensure startIndex <= endIndex
                    if (startIndex > endIndex)
                    {
                        Debug.Assert(false);

                        (startIndex, endIndex) = (endIndex, startIndex);
                    }

                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Row, startIndex, endIndex));
                }
                break;
            case XlBordersIndex.xlEdgeLeft:
                {
                    // For row ranges, use StartRow for both start and end since rows span all columns
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.StartRow - 1, range.StartColumn - 1);
                    ulong endIndex =
                    BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.EndRow - 1, range.StartColumn - 1);
                    // Ensure startIndex <= endIndex
                    if (startIndex > endIndex)
                    {
                        Debug.Assert(false);

                        (startIndex, endIndex) = (endIndex, startIndex);
                    }
                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Column, startIndex, endIndex));
                }
                break;
            case XlBordersIndex.xlEdgeRight:
                {
                    // For row ranges, use StartRow for both start and end since rows span all columns
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.StartRow - 1, range.EndColumn);
                    ulong endIndex =
                    BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.EndRow - 1, range.EndColumn);
                    // Ensure startIndex <= endIndex
                    if (startIndex > endIndex)
                    {
                        Debug.Assert(false);

                        (startIndex, endIndex) = (endIndex, startIndex);
                    }
                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Column, startIndex, endIndex));
                }
                break;
            case XlBordersIndex.xlInsideHorizontal:
                {
                    // Optimization: if range spans entire rows (StartColumn == 1 and EndColumn == MaxColumnCount),
                    // the border strip addresses are contiguous and can be merged into a single range
                    if (range.StartColumn == 1 && range.EndColumn == worksheet.MaxColumnCount)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.StartRow, range.StartColumn - 1);
                        ulong endIndex =
                            BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.EndRow - 1, range.EndColumn - 1);
                        borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Row, startIndex, endIndex));
                    }
                    else
                    {
                        for (int row = range.StartRow; row < range.EndRow; row++)
                        {
                            ulong startIndex =
                                BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, range.StartColumn - 1);
                            ulong endIndex =
                                BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, range.EndColumn - 1);
                            borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Row, startIndex, endIndex));
                        }
                    }
                }
                break;
            case XlBordersIndex.xlInsideVertical:
                {
                    // Optimization: if range spans entire columns (StartRow == 1 and EndRow == MaxRowCount),
                    // the border strip addresses are contiguous and can be merged into a single range
                    if (range.StartRow == 1 && range.EndRow == worksheet.MaxRowCount)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.StartRow - 1, range.StartColumn);
                        ulong endIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.EndRow - 1, range.EndColumn - 1);
                        borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Column, startIndex, endIndex));
                    }
                    else
                    {
                        for (int column = range.StartColumn; column < range.EndColumn; column++)
                        {
                            ulong startIndex =
                                BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.StartRow - 1, column);
                            ulong endIndex =
                                BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, range.EndRow - 1, column);
                            borderStripAddresses.Add(new BorderStripAddress(BorderStripType.Column, startIndex, endIndex));
                        }
                    }
                }
                break;
            case XlBordersIndex.xlDiagonalDown:
                {
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.StartRow, range.StartColumn);
                    ulong endIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.EndRow, range.EndColumn);
                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.DiagonalDown, startIndex, endIndex));
                }
                break;
            case XlBordersIndex.xlDiagonalUp:
                {
                    ulong startIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.StartRow, range.StartColumn);
                    ulong endIndex =
                    BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, range.EndRow, range.EndColumn);
                    borderStripAddresses.Add(new BorderStripAddress(BorderStripType.DiagonalUp, startIndex, endIndex));
                }
                break;
            default:
                break;
        }

        return borderStripAddresses;
    }
}