namespace Griddy.Spreadsheet;

public interface ICellEditor
{
    object? GetValue();
    void BeginEditing(Point location, Size size, object? value);
    void CancelEditing();
    void EndEditing();
}