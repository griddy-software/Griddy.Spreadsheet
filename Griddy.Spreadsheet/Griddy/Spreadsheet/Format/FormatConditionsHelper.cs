namespace Griddy.Spreadsheet.Format;

public sealed class FormatConditionsHelper
{
    public static IFormatConditions Merge(IFormatConditions destination, IFormatConditions source)
    {
        IFormatConditions merged = (IFormatConditions)destination.Clone();
        foreach (IFormatCondition formatCondition in source)
        {
            merged.Add(formatCondition.Type, formatCondition.Operator, formatCondition.Formula1, formatCondition.Formula2);
        }
        return merged;
    }
}