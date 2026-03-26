namespace Griddy.Spreadsheet;

public class Border : IBorder
{
    public System.Drawing.Color Color { get; set; }
    public X1LineStyle LineStyle { get; set; }
    public XlBorderWeight Weight { get; set; }

    public object Clone()
    {
        return new Border
        {
            Color = Color,
            LineStyle = LineStyle,
            Weight = Weight
        };
    }

    #region Methods

    #region IEquatable

    public bool Equals(IBorder? other)
    {
        return other is not null &&
               Color.Equals(other.Color) &&
               LineStyle == other.LineStyle &&
               Weight == other.Weight;
    }

    #endregion

    #region Overrides

    public override bool Equals(object? obj)
    {
        return Equals(obj as IBorder);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Color, LineStyle, Weight);
    }

    public override string ToString()
    {
        return $"Color: {Color}, LineStyle: {LineStyle}, Weight: {Weight}";
    }

    #endregion

    #endregion
}