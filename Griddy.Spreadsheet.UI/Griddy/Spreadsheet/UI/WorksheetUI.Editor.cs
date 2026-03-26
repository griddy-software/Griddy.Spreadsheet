using System.Diagnostics;
using Griddy.Spreadsheet.Model;
using WorksheetViewState = Griddy.Spreadsheet.View.WorksheetView.WorksheetViewState;

namespace Griddy.Spreadsheet.UI;

partial class WorkseetUI
{
    internal ICellEditor? CellEditor;
    private ICellEditor GetCellEditor(Type? type) => CellEditorRegistry.GetCellEditor(type);

    public void StartEdit(int rowIndex, int columnIndex, string value = "")
    {
        IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedCellsModel.GetMergedCell(rowIndex, columnIndex);
        Point p = new();
        Size cellSize;

        if (range is not null)
        {
            int startRow = range.StartRow;
            int startColumn = range.StartColumn;
            int endRow = range.EndRow;
            int endColumn = range.EndColumn;
            cellSize = SheetViewUtility.GetRangeCellSize(WorksheetViewImpl, startRow, startColumn, endRow, endColumn);
            p.X = WorksheetViewImpl.GetColumnVisibleLeftX(startColumn);
            p.Y = WorksheetViewImpl.GetRowVisibleTopY(startRow);
            //reset 
            rowIndex = startRow;
            columnIndex = startColumn;
        }
        else
        {
            cellSize = SheetViewUtility.GetCellSize(WorksheetView, rowIndex, columnIndex);

            p.X = WorksheetViewImpl.GetColumnVisibleLeftX(columnIndex);
            p.Y = WorksheetViewImpl.GetRowVisibleTopY(rowIndex);
        }

        if (range is null)
        {
            WorksheetViewImpl.GetPlainTextEditOverflowInsets(rowIndex, columnIndex, out int overflowLeft, out int overflowRight);
            if (overflowLeft > 0 || overflowRight > 0)
            {
                p.X -= overflowLeft;
                cellSize = new System.Drawing.Size(cellSize.Width + overflowLeft + overflowRight, cellSize.Height);
            }
        }

        IRange cellRange = Worksheet.Cells[rowIndex, columnIndex];
        object? cellValue = cellRange.Value;
        if (cellValue is null)
        {
            cellValue = cellRange.Formula;
            CellEditor = CellEditorRegistry.DefaultCellEditor;
        }
        else
        {
            CellEditor = GetCellEditor(cellValue?.GetType());
        }

        if (CellEditor is AbstractCellEditor abstractCellEditor)
        {
            abstractCellEditor.BindWorksheet(Worksheet);
        }

        WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInBeginEdit, true);
        if (value == "")
        {
            CellEditor.BeginEditing(p, cellSize, cellValue);
        }
        else
        {
            CellEditor.BeginEditing(p, cellSize, value);
        }

        WorksheetViewImpl.EditRowIndex = rowIndex;
        WorksheetViewImpl.EditColumnIndex = columnIndex;
    }

    public void CancelEdit()
    {
        CellEditor?.CancelEditing();
    }

    public void EndEdit()
    {
        if (!WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationInBeginEdit))
        {
            Debug.WriteLine("EndEdit called without a corresponding StartEdit.");
            return;
        }

        if (CellEditor is null)
        {
            return;
        }

        var value = CellEditor?.GetValue();
        CellEditor?.EndEditing();
        this.WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInBeginEdit, false);
        if (!WorksheetViewImpl.EditRowIndex.HasValue || !WorksheetViewImpl.EditColumnIndex.HasValue) return;
        int row = (int)WorksheetViewImpl.EditRowIndex;
        int column = (int)WorksheetViewImpl.EditColumnIndex;
        IRange cellRange = Worksheet.Cells[row, column];
        var cellValue = cellRange.Value;
        if (cellValue?.GetType() == typeof(SelectCellValue))
        {
            ((SelectCellValue)cellValue).SelectedIndex = (int)value;
            cellRange.Value = cellValue;
        }
        else
        {
            string valueString = value?.ToString() ?? "";
            // Text format (@): leading "=" is literal text, not a formula (Excel-compatible).
            if (valueString.TrimStart().StartsWith("=") && cellRange.NumberFormat != "@")
            {
                // formula
                //验证公式是否正确

                if (WorksheetImpl.CalcEngine.IsValidFormula(valueString))
                {
                    cellRange.Value = null;
                    cellRange.Formula = valueString;
                }
                else
                {
                    cellRange.Value = value;
                }
            }
            else
            {
                cellRange.Value = value;
            }
        }

        WorksheetViewImpl.EditRowIndex = null;
        WorksheetViewImpl.EditColumnIndex = null;
    }
}