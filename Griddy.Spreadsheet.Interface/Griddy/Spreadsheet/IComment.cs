namespace Griddy.Spreadsheet;

public interface IComment
{
    bool Visible { get; set; }
    string Text(string text, int? start = null, bool overwrite = false);
    void Delete();
}