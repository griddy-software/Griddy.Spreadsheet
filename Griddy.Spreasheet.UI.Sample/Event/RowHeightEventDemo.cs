namespace Griddy.Spreadsheet.UI.Sample;

internal class RowHeightEventDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        Worksheet worksheetImpl = (Worksheet)worksheet;
        worksheetImpl.RowHeightChanged += (s, e) =>
        {
            IRange ax = worksheet.Cells[e.StartRow, 1];
            ax.Value = $"Row {e.StartRow} To {e.EndRow} height changed to {e.Height}";
        };
        worksheetImpl.ColumnWidthChanged += (s, e) =>
        {
            
            IRange ax = worksheet.Cells[1, e.StartColumn];
            ax.Value = $"Column {e.StartColumn} To {e.EndColumn} width changed to {e.Width}";
        };
    }
}