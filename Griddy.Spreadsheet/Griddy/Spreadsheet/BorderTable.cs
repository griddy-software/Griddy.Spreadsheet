using System.Collections;

namespace Griddy.Spreadsheet;

internal interface IElementTable<T> : IEnumerable<T> where T : class,IEquatable<T>
{
    /// <summary>
    /// get the element by index
    /// if the index is out of range, return null
    /// </summary>
    /// <param name="index">the index to get the element from</param>
    /// <returns>the element at the index, if the index is out of range, return null</returns>
    T? this[int index] { get; }

    /// <summary>
    /// get the number of elements in the table
    /// </summary>
    /// <returns>the number of elements in the table</returns>
    int Count { get; }

    /// <summary>
    /// if the element is not in the table, return -1
    /// </summary>
    /// <param name="element">the element to get the index of</param>
    /// <returns>the index of the element, if the element is not in the table, return -1</returns>
    int GetIndex(T element);

    /// <summary>
    /// add the element to the table
    /// if the element is already in the table, do nothing
    /// </summary>
    /// <param name="element">the element to add</param>
    /// <returns>the index of the element</returns>
    int Add(T element);
}

public class ElementTable<T> : IElementTable<T> where T : class, IEquatable<T>
{
    private readonly int capacity;
    public ElementTable(int capacity)
    {
        this.capacity = capacity;
    }
    private List<T> _elements = new();
    private Dictionary<T, int> _indexes = new();

    public IEnumerator<T> GetEnumerator()
    {
        return _elements.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public T? this[int index]
    {
        get
        {
            if (index < 0 || index >= _elements.Count)
            {
                return null;
            }

            return this._elements[index];
        }
    }

    public int Count => _elements.Count;
    public int Capacity => capacity;

    public int GetIndex(T element)
    {
        return _indexes.GetValueOrDefault(element, -1);
    }

    public int Add(T element)
    {
        if (_elements.Count >= capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), $"Element table max is {capacity}");
        }
        if (_indexes.TryGetValue(element, out var i))
        {
            return i;
        }
        else
        {
            int index = _elements.Count;
            _elements.Add(element);
            _indexes.Add(element, index);
            return index;
        }
    }
}

public class BorderTable : ElementTable<IBorder>
{
    public BorderTable(int capacity) : base(capacity)
    {
    }
}

public class BordersTable : ElementTable<IBorders>
{
    public BordersTable(int capacity) : base(capacity)
    {
    }
}
