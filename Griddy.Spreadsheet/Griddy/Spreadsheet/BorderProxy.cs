namespace Griddy.Spreadsheet;

public sealed class BorderProxy : IBorder
{
    private IRange Range { get; set; }
    // private StyleManager StyleManager => ((Worksheet)Range.Worksheet).StyleManager;
    public static BorderProxy Create(IRange range) => new BorderProxy(range);
    public IBorder this[XlBordersIndex index] => throw new NotImplementedException();

    private BorderProxy(IRange range)
    {
        Range = range;
    }

    public Color Color
    {
        get
        {
            // return StyleManager.GetEffectiveStyle(Range.StartRow, Range.StartColumn).Borders?[index].Color ?? Color.Empty;
            throw new NotImplementedException();
        }
        set
        {
            // Border border = StyleManager.GetEffectiveStyle(Range.StartRow, Range.StartColumn).Borders?[index] ?? new Border();
        }
    }

    public X1LineStyle LineStyle { get; set; }
    public XlBorderWeight Weight { get; set; }

    #region Methods

    #region IEquatable

    public bool Equals(IBorder? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Color.Equals(other.Color) &&
               LineStyle == other.LineStyle &&
               Weight == other.Weight;
    }

    #endregion

    #region Overrides

    public override bool Equals(object? obj)
    {
        return obj is BorderProxy border && Equals(border);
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

    #region Clone

    public object Clone()
    {
        return new BorderProxy(Range)
        {
            Color = Color,
            LineStyle = LineStyle,
            Weight = Weight
        };
    }

    #endregion
    #endregion
}