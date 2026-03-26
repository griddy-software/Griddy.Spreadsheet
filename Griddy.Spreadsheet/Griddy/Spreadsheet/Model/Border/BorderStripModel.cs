using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Model;

public class BorderStripModel : IBorderStripModel
{
    private IntervalTreeULong<IBorder> _tree = new();

    public void SetBorder(ulong startIndex, ulong endIndex, IBorder border)
    {
        _tree.Insert(startIndex, endIndex, border);
    }

    public void RemoveBorder(ulong startIndex, ulong endIndex)
    {
        _tree.Delete(startIndex, endIndex);
    }

    public IBorder? GetBorder(ulong index)
    {
        return _tree.GetValueAtPoint(index);
        // IntervalWithValue<IBorder>? interval = _tree.QueryPoint(index);
        // if (interval is null)
        // {
        //     return null;
        // }
        //
        // return interval.Value;
    }

    public void Clear()
    {
        _tree = null;
    }

    public List<IntervalWithValue<IBorder>> GetBorderIntervals(ulong startIndex, ulong endIndex)
    {
        List<IntervalWithValue<IBorder>> intervals = new();
        foreach (var valueTuple in _tree.FindOverlapping(startIndex, endIndex))
        {
            intervals.Add(new IntervalWithValue<IBorder>(valueTuple.interval, valueTuple.value));
        }
        return intervals;
        // return _tree.QueryOverlapping(startIndex, endIndex);
    }
}