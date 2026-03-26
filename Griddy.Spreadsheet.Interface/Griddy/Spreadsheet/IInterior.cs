using System.Drawing;

namespace Griddy.Spreadsheet
{
    public interface IInterior : IEquatable<IInterior>, ICloneable
    {
        Color? Color { get; set; }
        XlPattern? Pattern { get; set; }
        Color? PatternColor { get; set; }
        float PatternTintAndShade { get; set; }
    }
}