using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet;

internal interface IBorderStrip
{
    void SetBorder(int startIndex, int endIndex, IBorder border);
    void RomoveBorder(int startIndex, int endIndex);
    IBorder? GetBorder(int index);
}

internal class BorderStrip : IBorderStrip
{
    private NonOverlappingIntervalTree<int, IBorder> _tree = new NonOverlappingIntervalTree<int, IBorder>();

    public void SetBorder(int startIndex, int endIndex, IBorder border)
    {
        _tree.Insert(startIndex, endIndex, border);
    }

    public void RomoveBorder(int startIndex, int endIndex)
    {
        _tree.Delete(startIndex, endIndex);
    }

    public IBorder? GetBorder(int index)
    {
        return _tree.QueryPoint(index)?.Value;
    }
}

public class BorderStrips
{
    private NonOverlappingIntervalTree<long, IBorder> _tree = new NonOverlappingIntervalTree<long, IBorder>();
}