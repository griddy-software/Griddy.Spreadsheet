namespace Griddy.Spreadsheet;

public class NamedRanges : List<INamedRange>, INamedRanges
{
    public new void Add(INamedRange namedRange)
    {
        if (string.IsNullOrEmpty(namedRange.Name))
        {
            throw new ArgumentException("Named range name cannot be null or empty.");
        }

        if (this.Any(nr => nr.Name == namedRange.Name))
        {
            throw new ArgumentException("Named range with the same name already exists.");
        }

        ((NamedRange)namedRange).NamedRanges = this;
        base.Add(namedRange);
    }
}