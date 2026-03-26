namespace Griddy.Spreadsheet;

public class Styles : List<IStyle>, IStyles
{
    public IStyle this[string name]
    {
        get
        {
            foreach (var style in this)
            {
                if (style.Name == name)
                {
                    return style;
                }
            }
            throw new ArgumentException("Style not found.");
        }
    }

    public new void Add(IStyle style)
    {
        string name = style.Name;
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException("Style name cannot be null or empty.");
        }
        
        if (this.Any(s => s.Name == name))
        {
            throw new ArgumentException("Style name already exists.");
        }

        ((Style)style).Styles = this;
        base.Add(style);
    }
}