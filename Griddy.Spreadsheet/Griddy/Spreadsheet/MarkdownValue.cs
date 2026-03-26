namespace Griddy.Spreadsheet;

public class MarkdownValue
{
    public string Value { get; set ;}
    public MarkdownValue()
    {
    }
    public MarkdownValue(string markdown)
    {
        this.Value = markdown;
    }
}