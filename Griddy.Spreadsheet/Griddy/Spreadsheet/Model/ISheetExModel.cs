namespace Griddy.Griddy.Spreadsheet.Model;

public interface ISheetExModel
{
    void InsertRows(int position, int number);
    void InsertColumns(int position, int number);
    void DeleteRows(int position, int number);
    void DeleteColumns(int position, int number);
}