namespace Griddy.Spreadsheet;

public class Interior : IInterior
{
    public static readonly Interior Empty = new Interior();

    #region Properties

    public Color? Color { get; set; } = System.Drawing.Color.Empty;
    public XlPattern? Pattern { get; set; } = XlPattern.xlPatternNone;
    public Color? PatternColor { get; set; } = System.Drawing.Color.Empty;
    public float PatternTintAndShade { get; set; }

    #endregion

    #region IEquatable

    public bool Equals(IInterior? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Color.Equals(other.Color) &&
               Pattern == other.Pattern &&
               PatternColor.Equals(other.PatternColor) &&
               PatternTintAndShade.Equals(other.PatternTintAndShade);
    }

    #endregion

    #region overrides

    public override bool Equals(object? obj)
    {
        return obj is Interior interior && Equals(interior);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Color, Pattern, PatternColor, PatternTintAndShade);
    }

    public override string ToString()
    {
        return
            $"Color: {Color}, Pattern: {Pattern}, PatternColor: {PatternColor}, PatternTintAndShade: {PatternTintAndShade}";
    }

    #endregion

    public object Clone()
    {
        return new Interior()
        {
            Color = Color,
            Pattern = Pattern,
            PatternColor = PatternColor,
            PatternTintAndShade = PatternTintAndShade
        };
    }
}