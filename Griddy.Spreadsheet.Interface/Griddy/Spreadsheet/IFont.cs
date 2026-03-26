using System.Drawing;

namespace Griddy.Spreadsheet
{
    public interface IFont : IEquatable<IFont>, ICloneable
    {
        string? Name { get; set; }
        Color? Color { get; set; }
        bool? Bold { get; set; }
        bool? Italic { get; set; }
        bool? Underline { get; set; }
        bool? Superscript { get; set; }
        bool? Subscript { get; set; }
        bool? StrikeThrough { get; set; }
        float? Size { get; set; }
    }
}