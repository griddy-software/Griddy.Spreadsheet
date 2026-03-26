using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Model;

public interface IBorderStripModel
{
    void SetBorder(ulong startIndex, ulong endIndex, IBorder border);
    void RemoveBorder(ulong startIndex, ulong endIndex);
    IBorder? GetBorder(ulong index);
    void Clear();
    List<IntervalWithValue<IBorder>> GetBorderIntervals(ulong startIndex, ulong endIndex);
}