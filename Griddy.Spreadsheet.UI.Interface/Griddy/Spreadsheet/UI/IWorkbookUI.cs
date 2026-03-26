using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.UI.Interface;

public interface IWorkbookUI
{
    void BindWorkbook(IWorkbook workbook);
    void PaintUI();
    void UnBindWorkbook();
}