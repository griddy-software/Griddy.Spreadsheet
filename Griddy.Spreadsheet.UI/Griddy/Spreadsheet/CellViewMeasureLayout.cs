namespace Griddy.Spreadsheet;

/// <summary>
/// Merge-aware horizontal span for <see cref="CellView.GetPreferredSize"/> (Cells[r,c] is 1×1; merged content uses <see cref="IRange.MergeArea"/> width).
/// </summary>
public static class CellViewMeasureLayout
{
    /// <summary>
    /// Layout width in view pixels for measuring wrapped / bounded content, aligned with <see cref="PlainTextCellView"/> wrap logic.
    /// </summary>
    public static int GetPreferredMeasureWidthPixels(IRange range, Worksheet worksheet)
    {
        IRange span = range.MergeArea.Count > 1 ? range.MergeArea : range;
        double px = UnitConverter.PointsToPixels(span.Width) * worksheet.Zoom;
        return Math.Max(1, (int)Math.Round(px - 4.0));
    }
}
