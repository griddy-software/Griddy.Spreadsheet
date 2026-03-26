using System.Diagnostics;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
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
            int startRowIndex = range.StartRow;
            int startColumnIndex = range.StartColumn;
            int endRowIndex = range.EndRow;
            int endColumnIndex = range.EndColumn;
            cellSize = SSUtility.GetRangeCellSize(this.Worksheet, startRowIndex, startColumnIndex, endRowIndex, endColumnIndex);
            p.X = GetColumnVisibleLeftX(startColumnIndex);
            p.Y = GetRowVisibleTopY(startRowIndex);
            //reset 
            rowIndex = startRowIndex;
            columnIndex = startColumnIndex;
        }
        else
        {
            cellSize = SSUtility.GetCellSize(this.Worksheet, rowIndex, columnIndex);

            p.X = GetColumnVisibleLeftX(columnIndex);
            p.Y = GetRowVisibleTopY(rowIndex);
        }

        if (range is null)
        {
            GetPlainTextEditOverflowInsets(rowIndex, columnIndex, out int overflowLeft, out int overflowRight);
            if (overflowLeft > 0 || overflowRight > 0)
            {
                p.X -= overflowLeft;
                cellSize = new System.Drawing.Size(cellSize.Width + overflowLeft + overflowRight, cellSize.Height);
            }
        }

        object? cellValue = WorksheetImpl.ValueSheetModel.GetValue(rowIndex, columnIndex);
        if (cellValue is null)
        {
            cellValue = WorksheetImpl.FormulaSheetModel.GetValue(rowIndex, columnIndex);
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

        this.SheetState.SetState(WorksheetViewState.OperationInBeginEdit, true);
        if (value == "")
        {
            CellEditor.BeginEditing(p, cellSize, cellValue);
        }
        else
        {
            CellEditor.BeginEditing(p, cellSize, value);
        }

        EditRowIndex = rowIndex;
        EditColumnIndex = columnIndex;
    }

    public void CancelEdit()
    {
        CellEditor?.CancelEditing();
    }

    public void EndEdit()
    {
        if (!this.SheetState.GetState(WorksheetViewState.OperationInBeginEdit))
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
        this.SheetState.SetState(WorksheetViewState.OperationInBeginEdit, false);
        if (!EditRowIndex.HasValue || !EditColumnIndex.HasValue) return;

        var cellValue = WorksheetImpl.ValueSheetModel.GetValue((int)EditRowIndex, (int)EditColumnIndex);
        if (cellValue?.GetType() == typeof(SelectCellValue))
        {
            ((SelectCellValue)cellValue).SelectedIndex = (int)value;
            Worksheet.Cells[EditRowIndex.Value, EditColumnIndex.Value].Value = cellValue;
        }
        else
        {
            string valueString = value?.ToString() ?? "";
            IRange cellRange = Worksheet.Cells[EditRowIndex.Value, EditColumnIndex.Value];
            // Text format (@): leading "=" is literal text, not a formula (Excel-compatible).
            if (valueString.StartsWith("=") && cellRange.NumberFormat != "@")
            {
                // formula
                //验证公式是否正确
                if (WorkbookImpl.CalcEngine.IsValidFormula(valueString))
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

        EditRowIndex = null;
        EditColumnIndex = null;
    }
}