namespace Griddy.Spreadsheet;

public class CellAddress
{
    public static readonly CellAddress A1 = new(0, 0);

    #region properties
    public int RowIndex { get; private set; }
    public int ColumnIndex { get; private set; }

    #endregion

    #region  constructors
    public CellAddress(int rowIndex, int columnIndex)
    {
        RowIndex = rowIndex;
        ColumnIndex = columnIndex;
    }

    public CellAddress(string address)
    {
        int length = address.Length;
        int loc = 0;
        for (; loc < length; loc++)
        {
            char c = address[loc];
            if (char.IsDigit(c)) { break; }
        }
        string sCol = address.Substring(0, loc);
        string sRow = address.Substring(loc);
        this.RowIndex = int.Parse(sRow) - 1;
        this.ColumnIndex = CellReference.ConvertColStringToIndex(sCol);
    }
    #endregion

    #region ovrerrides
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj is CellAddress address)
        {
            return (RowIndex == address.RowIndex && ColumnIndex == address.ColumnIndex);
        }
        return false;
    }

    public override int GetHashCode()
    {
        return this.RowIndex ^ this.ColumnIndex;
    }

    public override string ToString()
    {
        return CellReference.ConvertNumberToColString(this.ColumnIndex) + (this.RowIndex + 1);
    }

    #endregion

    public string FormatAsString()
    {
        return CellReference.ConvertNumberToColString(this.ColumnIndex) + (this.RowIndex + 1);
    }

    public string FormatAsR1C1String()
    {
        return new CellReference(this.RowIndex, this.ColumnIndex).FormatAsR1C1String();
    }
}