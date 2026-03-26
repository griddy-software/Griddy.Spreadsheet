namespace Griddy.Spreadsheet.View;

public class ViewContext : Dictionary<string, object>
{
    public Graphics Graphics { get; }

    public ViewContext(Graphics graphics)
    {
        Graphics = graphics;
    }
}