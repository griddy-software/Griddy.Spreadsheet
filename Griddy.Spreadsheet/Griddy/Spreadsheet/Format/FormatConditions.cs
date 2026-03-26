namespace Griddy.Spreadsheet.Format;

public class FormatConditions : List<IFormatCondition>, IFormatConditions
{
    public IFormatCondition Add(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "", string formula2 = "")
    {
        FormatCondition formatCondition = new FormatCondition(this, type, @operator, formula1, formula2);
        Add(formatCondition);
        return formatCondition;
    }

    public void Delete()
    {
        this.Clear();
    }

    public new int Count => base.Count;

    public bool Equals(IFormatConditions? other)
    {
        throw new NotImplementedException();
    }

    public object Clone()
    {
        FormatConditions formatConditions = new FormatConditions();

        foreach (IFormatCondition formatCondition in this)
        {
            formatConditions.Add(formatCondition.Type, formatCondition.Operator, formatCondition.Formula1, formatCondition.Formula2);
        }
        return formatConditions;
    }
}