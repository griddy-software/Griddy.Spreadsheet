using System.Diagnostics;

namespace Griddy.Spreadsheet.UI;


/// <summary>
/// Manages the selection state for a worksheet, supporting single and multiple area selections.
/// </summary>
internal class Selection
{
    private IRange? _previousResultSelection;
    private IRange? _resultSelection;
    private IRange? _currentSelection;
    private readonly IWorksheet _worksheet;
    private IRange? _startRange;
    private IRange? _endRange;
    public Selection(IWorksheet worksheet)
    {
        _worksheet = worksheet ?? throw new ArgumentNullException(nameof(worksheet));
    }

    /// <summary>
    /// Gets the current selection range (may be a multi-area range).
    /// </summary>
    private IRange? Current => _currentSelection;

    public IRange? Value => _resultSelection;
    /// <summary>
    /// Resets the selection to null.
    /// </summary>
    public void Reset()
    {
        _startRange = _endRange = null;
        _currentSelection = null;
    }

    /// <summary>
    /// Feeds a new range into the selection. Supports different modes:
    /// - Normal (isAdditive=false, isExtend=false): Replaces current selection
    /// - Additive (isAdditive=true): Adds to existing selection (multi-area)
    /// - Extend (isExtend=true): Extends current selection to include new range
    /// </summary>
    /// <param name="range">The range to add or set as selection.</param>
    /// <param name="isAdditive">If true, adds the range to existing selection (multi-area). If false, replaces or extends selection.</param>
    /// <param name="isExtend">If true, extends the current selection to include the new range (like Shift+click).</param>
    public void Feed(IRange range, bool isAdditive = false, bool isExtend = false)
    {
        Debug.Assert(_startRange != null);
        if (isAdditive)
        {
            _endRange = range;
            _currentSelection = Application.Union(_startRange, _endRange);
            _previousResultSelection = _resultSelection is not null ? (IRange)_resultSelection.Clone() : null;
            // Replace the last chained area (anchor from StartFeed), do not append each mousemove — overlapping
            // rectangles stack the semi-transparent selection fill (ghosting).
            _resultSelection = ReplaceLastRangeInChain(_resultSelection, _currentSelection);
        }
        else if(isExtend)
        {
            _endRange = range;
            _previousResultSelection = _resultSelection is not null ? (IRange)_resultSelection.Clone() : null;
            _currentSelection = Application.Union(_startRange, _endRange);
            _resultSelection = _currentSelection;
        }
        else
        {
            // Drag rectangle: always anchor to _startRange. Do not union with the previous selection or
            // shrinking back (moving toward the anchor) has no effect — the old rect already contains the new cell.
            _endRange = range;
            _previousResultSelection = _resultSelection is not null ? (IRange)_resultSelection.Clone() : null;
            _currentSelection = Application.Union(_startRange, _endRange);
            _resultSelection = _currentSelection;
        }
    }

    public void StartFeed(IRange range,bool isAdditive = false,bool isExtend = false)
    {
        _startRange = range;
        _endRange = null;
        _currentSelection = range;
        if (isAdditive)
        {
            _previousResultSelection = _resultSelection is not null ? (IRange)_resultSelection.Clone() : null;
            if (_resultSelection != null)
            {
                _resultSelection = LinkRanges(_resultSelection, _currentSelection);
            }
            else
            {
                _resultSelection = range;
            }
        }
        else
        {
            _previousResultSelection = null;
            _resultSelection = range;
        }
    }

    public void EndFeed(IRange range, bool isAdditive = false, bool isExtend = false)
    {
        _previousResultSelection = _resultSelection is not null ? (IRange)_resultSelection.Clone() : null;
        Debug.Assert(_startRange != null);
        if (isAdditive)
        {
            _endRange = range;
            _currentSelection = Application.Union(_startRange, _endRange);
            _resultSelection = ReplaceLastRangeInChain(_resultSelection, _currentSelection);
        }
        else
        {
            _endRange = range;
            _currentSelection = Application.Union(_startRange, _endRange);
            _resultSelection = _currentSelection;
        }
    }
    /// <summary>
    /// Expands the current selection based on direction for keyboard navigation (e.g. Shift+Arrow keys).
    /// </summary>
    /// <param name="direction">The direction to expand the selection</param>
    public void ExpandSelection()
    {
        if (_currentSelection == null)
        {
            return; // Nothing to expand
        }
        
    }
    
    /// <summary>
    /// Checks if the selection has changed since the last check.
    /// </summary>
    public bool IsChanged()
    {
        if (_previousResultSelection == null && _resultSelection == null)
            return false;

        if (_previousResultSelection == null || _resultSelection == null)
            return true;

        // Compare ranges - for multi-area ranges, we need to check all areas
        return !RangesEqual(_previousResultSelection, _resultSelection);
    }

    /// <summary>
    /// Replaces the last range in a multi-area chain. Single-node chain is replaced entirely by <paramref name="newLast"/>.
    /// </summary>
    private static IRange ReplaceLastRangeInChain(IRange? chainRoot, IRange newLast)
    {
        if (chainRoot is null)
            return newLast;

        ArgumentNullException.ThrowIfNull(newLast);
        Range newLastRange = (Range)newLast;

        Range root = (Range)chainRoot;
        if (root.Next is null)
            return newLastRange;

        Range cur = root;
        while (cur.Next!.Next is not null)
            cur = cur.Next!;
        cur.Next = newLastRange;
        return chainRoot;
    }

    /// <summary>
    /// Unions two ranges into a multi-area range by linking them via the Next property.
    /// </summary>
    private IRange LinkRanges(IRange range1, IRange range2)
    {
        Range rangeImpl1 = (Range)range1;
        Range rangeImpl2 = (Range)range2;
        Range currentRange = rangeImpl1;
        while (currentRange.Next!= null)
        {
            currentRange = (Range)currentRange.Next;
        }
        currentRange.Next = rangeImpl2;
        return range1;
    }

    /// <summary>
    /// Extends the current range to include the new range. This creates the smallest
    /// rectangular range that contains both ranges, similar to Shift+click behavior in Excel.
    /// </summary>
    /// <param name="currentRange">The current selection range</param>
    /// <param name="newRange">The new range to extend to</param>
    /// <returns>A range that encompasses both input ranges</returns>
    private IRange ExtendRange(IRange currentRange, IRange newRange)
    {

        throw new NotImplementedException();
    }

    /// <summary>
    /// Compares two ranges for equality, including multi-area ranges.
    /// </summary>
    private bool RangesEqual(IRange range1, IRange range2)
    {
        // Fallback to Areas collection comparison if not Range implementations
        var areas1 = range1.Areas;
        var areas2 = range2.Areas;

        if (areas1.Count != areas2.Count)
            return false;

        for (int i = 1; i <= areas1.Count; i++)
        {
            var area1 = areas1[i];
            var area2 = areas2[i];

            if (!area1.Worksheet.Equals(area2.Worksheet) ||
                area1.StartRow != area2.StartRow ||
                area1.StartColumn != area2.StartColumn ||
                area1.EndRow != area2.EndRow ||
                area1.EndColumn != area2.EndColumn)
            {
                return false;
            }
        }
        return true;
    }
}
