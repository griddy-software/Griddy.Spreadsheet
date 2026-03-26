namespace Griddy.Spreadsheet.Model;

public interface ISizeModel
{
    void SetSize(int index, short size);
    void SetSize(int start, int end, short size);
    short GetSize(int index);
}