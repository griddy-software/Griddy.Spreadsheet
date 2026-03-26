namespace Griddy.Spreadsheet;

public interface IFormatConditions: IList<IFormatCondition>,IEnumerable<IFormatCondition>,IEquatable<IFormatConditions>,ICloneable
{
    IFormatCondition Add(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "", string formula2 = "");
    void Delete();
}