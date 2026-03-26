using Griddy.Drawing.Shapes;

namespace Griddy.Spreadsheet;

public class Hyperlink : IHyperlink
{
    public string Name { get; }
    public string Address { get; set; }
    private string textToDisplay = string.Empty;
    public string TextToDisplay
    {
        get
        {
            if (textToDisplay == string.Empty)
            {
                return Address;
            }
            return textToDisplay;
        }
        set
        {
            textToDisplay = value;
        }
    }
    public IRange Range { get; private set; }

    internal IHyperlinks Hyperlinks { get; }

    public Hyperlink(IRange range, string address)
    {
        this.Range = range;
        this.Address = address;
    }

    public void Delete()
    {
        Hyperlinks.Remove(this);
    }


    public bool Equals(IHyperlink? other)
    {
        return other is Hyperlink hyperlink &&
               Name.Equals(hyperlink.Name) &&
               Address.Equals(hyperlink.Address) &&
               TextToDisplay.Equals(hyperlink.TextToDisplay);
    }

    public override bool Equals(object? obj)
    {
        throw new NotImplementedException();
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            Name,
            Address,
            TextToDisplay);
    }
}

public class Hyperlinks : List<IHyperlink>, IHyperlinks
{
    private IWorksheet Worksheet { get; }

    public Hyperlinks(IWorksheet worksheet)
    {
        Worksheet = worksheet;
    }

    public void Add(object anchor, string address, string subAddress = "", string screenTip = "",
        string textToDisplay = "")
    {
        if (anchor is IRange range)
        {
            IHyperlink hyperlink = new Hyperlink(range, address);
            hyperlink.TextToDisplay = textToDisplay;
            Add(hyperlink);
        }
        else if (anchor is Shape)
        {
        }
        else
        {
            //参数错误
            throw new ArgumentException("anchor is not a range or shape");
        }
    }

    public void Delete()
    {
        Clear();
    }
}

internal class HyperlinksProxy : List<IHyperlink>, IHyperlinks
{
    internal Worksheet Worksheet { get; }

    public HyperlinksProxy(Worksheet worksheet)
    {
        Worksheet = worksheet;
    }

    public void Add(object anchor, string address, string subAddress = "", string screenTip = "",
        string textToDisplay = "")
    {
        if (anchor is IRange range)
        {
            IHyperlink hyperlink = new Hyperlink(range, address);
            hyperlink.TextToDisplay = textToDisplay;
            Add(hyperlink);
            Worksheet.HyperlinkRangeModel.SetValue(range.StartRow, range.StartColumn, range.EndRow, range.EndColumn,
                hyperlink);
        }
        else if (anchor is Shape)
        {
        }
        else
        {
            //参数错误
            throw new ArgumentException("anchor is not a range or shape");
        }
    }

    public void Delete()
    {
        this.Clear();
        Worksheet.HyperlinkRangeModel.Clear();
    }
}