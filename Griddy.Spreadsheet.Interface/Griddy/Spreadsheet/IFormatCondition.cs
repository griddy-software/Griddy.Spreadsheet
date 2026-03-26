namespace Griddy.Spreadsheet;

public interface IFormatCondition: IEquatable<IFormatCondition>,ICloneable
{
    string Text { get; set; }
    XlFormatConditionType Type { get; }
    XlFormatConditionOperator Operator { get; }
    IBorders Borders { get; }
    IFont Font { get; }
    IInterior Interior { get; }
    string Formula1 { get; }
    string Formula2 { get; }
    
    void Delete();
}