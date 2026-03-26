namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    internal void Undo()
    {
        WorksheetImpl.Undo();
        RefreshView();
    }

    internal void Redo()
    {
        WorksheetImpl.Redo();
        RefreshView();
    }
}