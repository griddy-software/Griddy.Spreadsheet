using System.Collections;

namespace Griddy.Spreadsheet;

/// <summary>
/// Represents a collection of Range objects that represent all the ranges in a multiple-area selection.
/// For a single selection, the Areas collection contains one object—the original Range object itself.
/// For a multiple-area selection, the Areas collection contains one object for each selected area.
/// This class directly uses the Range's linked list structure without maintaining a separate list.
/// </summary>
public class Areas : IAreas
{
    private readonly Range _rootRange;

    /// <summary>
    /// Initializes a new instance of the Areas collection from a Range.
    /// </summary>
    /// <param name="range">The Range object to extract areas from.</param>
    internal Areas(Range range)
    {
        _rootRange = range ?? throw new ArgumentNullException(nameof(range));
    }

    /// <summary>
    /// Gets the number of areas in the collection by traversing the linked list.
    /// </summary>
    public int Count
    {
        get
        {
            int count = 0;
            Range? current = _rootRange;
            while (current != null)
            {
                count++;
                current = current.Next;
            }
            return count;
        }
    }

    /// <summary>
    /// Gets the Range object at the specified index (1-based, matching Excel behavior).
    /// </summary>
    /// <param name="index">The index of the range to retrieve (1-based).</param>
    /// <returns>The Range object at the specified index.</returns>
    public IRange this[int index]
    {
        get
        {
            if (index < 1)
                throw new ArgumentOutOfRangeException(nameof(index), 
                    "Index must be at least 1.");

            // Traverse the linked list to find the range at the specified index
            Range? current = _rootRange;
            int currentIndex = 1;
            
            while (current != null)
            {
                if (currentIndex == index)
                    return current;
                
                current = current.Next;
                currentIndex++;
            }

            throw new ArgumentOutOfRangeException(nameof(index), 
                $"Index must be between 1 and {Count} (inclusive).");
        }
    }

    /// <summary>
    /// Returns an enumerator that iterates through the Areas collection by traversing the linked list.
    /// </summary>
    public IEnumerator<IRange> GetEnumerator()
    {
        Range? current = _rootRange;
        while (current != null)
        {
            yield return current;
            current = current.Next;
        }
    }

    /// <summary>
    /// Returns an enumerator that iterates through the Areas collection.
    /// </summary>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
