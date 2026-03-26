using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.Spreadsheet;

public sealed class CellViewRegistry
{
    private static readonly Dictionary<Type, ICellView> _cellViews = [];
    public static ICellView DefaultCellView = null!;

    public static ICellView GetCellView(Type? cellType)
    {
        if (cellType is null)
        {
            return DefaultCellView;
        }

        if (_cellViews.TryGetValue(cellType, out var view))
        {
            return view;
        }

        return DefaultCellView;
    }
    
    public static void Register(Type cellType, ICellView cellView)
    {
        _cellViews[cellType] = cellView;
    }

    public static void Register(Type[] cellTypes, ICellView cellView)
    {
        for (int i = 0; i < cellTypes.Length; i++)
        {
            _cellViews[cellTypes[i]] = cellView;
        }
    }

    public static void Unregister(Type cellType)
    {
        _cellViews.Remove(cellType);
    }
}

