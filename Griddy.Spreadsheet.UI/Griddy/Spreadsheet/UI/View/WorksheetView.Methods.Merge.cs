using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    void Merge()
    {
        IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
        IRange? selection = WorkseetUiImpl.Selection.Value;

        if (selection is not null)
        {
            int startRow = selection.StartRow;
            int startColumn = selection.StartColumn;
            int endRow = selection.EndRow;
            int endColumn = selection.EndColumn;
            List<IRange> mergedCells = mergedCellsModel.GetMergedCell(startRow, startColumn, endRow, endColumn);
            if (mergedCells.Count > 0)
            {
                foreach (var item in mergedCells)
                {
                    mergedCellsModel.UnMerge(item.StartRow, item.StartColumn);
                }
            }
            else
            {
                mergedCellsModel.Merge(startRow, startColumn, endRow, endColumn);
            }

            RefreshView();
        }
    }
}