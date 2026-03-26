namespace Griddy.Spreadsheet;

public sealed class WorkSheetHelper
{
    public static int ConvertToRowCoordinate(IWorksheet worksheet, int row, int column)
    {
        return worksheet.MaxRowCount * row + column;
    }
    
    public static IEnumerable<int> ConvertToRowCoordinates(IWorksheet worksheet, int startRow, int startColumn, int endRow, int endColumn)
    {
        for (int row = startRow; row <= endRow; row++)
        {
            for (int column = startColumn; column <= endColumn; column++)
            {
                yield return ConvertToRowCoordinate(worksheet, row, column);
            }
        }
    }

    public static int ConvertToColumnCoordinate(IWorksheet worksheet, int row, int column)
    {
        return worksheet.MaxColumnCount * column + row;
    }

    public static (int, int) ConvertToCellCoordinate(IWorksheet worksheet, int rowCoordinate)
    {
        throw new NotImplementedException();
    }
}