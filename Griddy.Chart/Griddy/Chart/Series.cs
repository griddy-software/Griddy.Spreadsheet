using Griddy.Spreadsheet;

namespace Griddy.Chart;

/// <summary>
/// Minimal model aligned with Excel VBA Series.
/// </summary>
public sealed class Series
{
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// X values (categories). May be empty for some chart types.
    /// </summary>
    public IReadOnlyList<object?> XValues { get; internal set; } = Array.Empty<object?>();

    /// <summary>
    /// Y values (data points).
    /// </summary>
    public IReadOnlyList<object?> Values { get; internal set; } = Array.Empty<object?>();

    /// <summary>
    /// Optional original range the series came from.
    /// </summary>
    public IRange? SourceRange { get; internal set; }
}

