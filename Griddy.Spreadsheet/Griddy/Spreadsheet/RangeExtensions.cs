namespace Griddy.Spreadsheet;

public static class RangeExtensions
{
    /// <summary>
    /// 将IRange转换为System.Drawing.Rectangle
    /// </summary>
    public static Rectangle ToRectangle(this IRange range)
    {
        return new Rectangle(
            range.StartColumn,
            range.StartRow,
            range.ColumnCount,
            range.RowCount
        );
    }
}