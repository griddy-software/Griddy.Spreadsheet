namespace Griddy.Spreadsheet;

public sealed class CellEditorRegistry
{
    private static Dictionary<Type, ICellEditor> cellEditors = [];
    public static ICellEditor DefaultCellEditor = null!;

    public static ICellEditor GetCellEditor(Type? cellType)
    {
        if (cellType is null) { return DefaultCellEditor; }
        if (cellEditors.TryGetValue(cellType, out var editor))
        {
            return editor;
        }
        return DefaultCellEditor;
    }

    public static void Register(Type cellType, ICellEditor editor)
    {
        cellEditors[cellType] = editor;
    }

    public static void Register(Type[] cellTypes, ICellEditor editor)
    {
        for (int i = 0; i < cellTypes.Length; i++)
        {
            cellEditors[cellTypes[i]] = editor;
        }
    }

    public static void Unregister(Type cellType)
    {
        cellEditors.Remove(cellType);
    }
}

