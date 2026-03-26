namespace Griddy.Spreadsheet.UI.Interface;

public interface IEditor
{
    void Show(object? value);
    object? GetValue();
    void Close();
}