using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.UI.Interface;

public interface IWorksheetUI
{
    void BindWorksheet(IWorksheet worksheet);
    void PaintSheetUI();
    void UnBindWorksheet();
    ICellView GetCellView(Type type);
}