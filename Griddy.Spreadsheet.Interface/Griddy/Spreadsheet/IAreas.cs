namespace Griddy.Spreadsheet;

/// <summary>
/// Represents a collection of Range objects that represent all the ranges in a multiple-area selection.
/// </summary>
public interface IAreas : IReadOnlyList<IRange>
{
    /// <summary>
    /// Gets the number of areas in the collection.
    /// </summary>
    new int Count { get; }

    /// <summary>
    /// Gets the Range object at the specified index.
    /// </summary>
    /// <param name="index">The index of the range to retrieve (1-based).</param>
    /// <returns>The Range object at the specified index.</returns>
    new IRange this[int index] { get; }
}
