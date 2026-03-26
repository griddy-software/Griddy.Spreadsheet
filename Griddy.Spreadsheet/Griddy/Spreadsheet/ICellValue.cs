namespace Griddy.Spreadsheet;

public interface ICellValue
{
    
}
public class SelectCellValue : ICellValue
{
    public object[] Values { get; set; }
    private int _selectedIndex;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value < 0 || value > Values.Length - 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            _selectedIndex = value;
        }
    }

    public object SelectedValue => Values[SelectedIndex];

    public SelectCellValue(object[] objects, int selected)
    {
        Values = objects;
        SelectedIndex = selected;
    }
}