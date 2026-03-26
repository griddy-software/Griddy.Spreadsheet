using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet;

public class CellReference
{
    private static readonly char ABSOLUTE_REFERENCE_MARKER = '$';
    private static readonly char SHEET_NAME_DELIMITER = '!';
    private static char SPECIAL_NAME_DELIMITER = '\'';

    private static readonly Regex CELL_REF_PATTERN =
        new Regex("(\\$?[A-Z]+)?" + "(\\$?[0-9]+)?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex STRICTLY_CELL_REF_PATTERN =
        new Regex("(\\$?[A-Z]+)?" + "(\\$?[0-9]+)?", RegexOptions.Compiled);

    private static readonly Regex COLUMN_REF_PATTERN = new Regex("\\$?([A-Z]+)");
    private static readonly Regex ROW_REF_PATTERN = new Regex("\\$?([0-9]+)");

    private static readonly Regex NAMED_RANGE_NAME_PATTERN = new Regex("[_A-Z][_.A-Z0-9]*");

    private readonly string sheetName = string.Empty;
    private readonly int row;
    private readonly int column;
    private readonly bool isRowAbs;
    private readonly bool isColumnAbs;

    public static byte CELL_TYPE = 0x00;
    public static byte ROW_TYPE = 0x01;
    public static byte COLUMN_TYPE = 0x02;

    public CellReference(string cellRef)
    {
        if (cellRef.EndsWith("#REF!", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Cell reference invalid: " + cellRef);
        }

        CellRefParts parts = SeparateRefParts(cellRef);
        sheetName = parts.sheetName;

        string colRef = parts.colRef;
        isColumnAbs = (colRef.Length > 0) && colRef[0] == '$';
        if (isColumnAbs)
        {
            colRef = colRef.Substring(1);
        }

        if (colRef.Length == 0)
        {
            column = -1;
        }
        else
        {
            column = ConvertColStringToIndex(colRef);
        }

        string rowRef = parts.rowRef;
        isRowAbs = (rowRef.Length > 0) && rowRef[0] == '$';
        if (isRowAbs)
        {
            rowRef = rowRef.Substring(1);
        }

        if (rowRef.Length == 0)
        {
            row = -1;
        }
        else
        {
            // throws NumberFormatException if rowRef is not convertible to an int
            row = int.Parse(rowRef); // -1 to convert 1-based to zero-based
        }
    }

    public CellReference(int row, int col) : this(row, col, false, false)
    {
    }

    public CellReference(int row, int col, bool pAbsRow, bool pAbsColumn) :
        this(string.Empty, row, col, pAbsRow, pAbsColumn)
    {
    }

    public CellReference(string sheetName, int row, int col, bool pAbsRow, bool pAbsColumn)
    {
        if (row < 0)
        {
            throw new ArgumentOutOfRangeException("row index may not be negative!");
        }

        if (col < 0)
        {
            throw new ArgumentOutOfRangeException("col value may not be negative!");
        }

        this.sheetName = sheetName;
        this.row = row;
        this.column = col;
        this.isRowAbs = pAbsRow;
        this.isColumnAbs = pAbsColumn;
    }
    public string SheetName { get { return this.sheetName; } }

    public int Row => this.row;

    public int Column => this.column;

    public byte Type
    {
        get
        {
            if (Row == -1)
            {
                return COLUMN_TYPE;
            }
            else if (Column == -1)
            {
                return ROW_TYPE;
            }
            else
            {
                return CELL_TYPE;
            }
        }
    }

    public static (int row, int column) Parse(string cellReference)
    {
        var match = CELL_REF_PATTERN.Match(cellReference);
        if (!match.Success)
        {
            throw new ArgumentException("Invalid cell reference format");
        }

        return (int.Parse(match.Groups[2].Value), ConvertColStringToIndex(match.Groups[1].Value));
    }

    /// <summary>
    /// 'A' -> 0 'Z' -> 25 'AA' -> 26 'IV' -> 255
    /// </summary>
    /// <param name="colRef"></param>
    /// <returns></returns>
    public static int ConvertColStringToIndex(string colRef)
    {
        int retval = 0;
        char[] refs = colRef.ToUpper().ToCharArray();
        for (int index = 0; index < refs.Length; index++)
        {
            char ch = refs[index];
            if (ch == '$')
            {
                if (index != 0)
                {
                    throw new ArgumentException("Bad col ref format '" + colRef + "'");
                }

                continue;
            }

            retval = (retval * 26) + (ch - 'A') + 1;
        }

        //return retval - 1;
        return retval;
    }

    public static string ConvertNumberToColString(int col)
    {
        int excelColNum = col;

        StringBuilder colRef = new(2);
        int colRemain = excelColNum;

        while (colRemain > 0)
        {
            int thisPart = colRemain % 26;
            if (thisPart == 0)
            {
                thisPart = 26;
            }

            colRemain = (colRemain - thisPart) / 26;

            // The letter A is at 65
            char colChar = (char)(thisPart + 64);
            colRef.Insert(0, colChar);
        }

        return colRef.ToString();
    }

    public string FormatAsString(bool includeSheetName = true)
    {
        StringBuilder stringBuilder = new(32);
        if (includeSheetName && sheetName != null)
        {
        }

        AppendCellReference(stringBuilder);
        return stringBuilder.ToString();
    }

    public string FormatAsR1C1String()
    {
        return FormatAsR1C1String(true);
    }

    public string FormatAsR1C1String(bool includeSheetName)
    {
        StringBuilder stringBuilder = new StringBuilder(32);
        if (includeSheetName && sheetName != null)
        {
        }

        AppendR1C1CellReference(stringBuilder);
        return stringBuilder.ToString();
    }

    void AppendCellReference(StringBuilder sb)
    {
        if (column != -1)
        {
            if (isColumnAbs)
            {
                sb.Append(ABSOLUTE_REFERENCE_MARKER);
            }

            sb.Append(ConvertNumberToColString(column));
        }

        if (row != -1)
        {
            if (isRowAbs)
            {
                sb.Append(ABSOLUTE_REFERENCE_MARKER);
            }

            sb.Append(Row);
        }
    }

    void AppendR1C1CellReference(StringBuilder sb)
    {
        if (row != -1)
        {
            sb.Append('R').Append(row);
        }

        if (column != -1)
        {
            sb.Append('C').Append(column);
        }
    }

    internal class CellRefParts
    {
        public string sheetName;
        public string rowRef;
        public string colRef;

        internal CellRefParts(string sheetName, string rowRef, string colRef)
        {
            this.sheetName = sheetName;
            this.rowRef = (rowRef != null) ? rowRef : "";
            this.colRef = (colRef != null) ? colRef : "";
        }
    }

    private static CellRefParts SeparateRefParts(string reference)
    {
        int plingPos = reference.LastIndexOf(SHEET_NAME_DELIMITER);
        string sheetName = parseSheetName(reference, plingPos);
        string cell = reference.Substring(plingPos + 1).ToUpper();
        Match matcher = CELL_REF_PATTERN.Match(cell);
        if (!matcher.Success)
        {
            throw new ArgumentException("Invalid CellReference: " + reference);
        }

        String col = matcher.Groups[1].Value;
        String row = matcher.Groups[2].Value;

        return new CellRefParts(sheetName, row, col);
    }

    private static string parseSheetName(string reference, int indexOfSheetNameDelimiter)
    {
        if (indexOfSheetNameDelimiter < 0)
        {
            return String.Empty;
        }

        bool isQuoted = reference[0] == SPECIAL_NAME_DELIMITER;
        if (!isQuoted)
        {
            // sheet names with spaces must be quoted
            if (!reference.Contains(" "))
            {
                return reference.Substring(0, indexOfSheetNameDelimiter);
            }
            else
            {
                throw new ArgumentException("Sheet names containing spaces must be quoted: (" + reference + ")");
            }
        }

        int lastQuotePos = indexOfSheetNameDelimiter - 1;
        if (reference[lastQuotePos] != SPECIAL_NAME_DELIMITER)
        {
            throw new ArgumentException("Mismatched quotes: (" + reference + ")");
        }

        // TODO - refactor cell reference parsing logic to one place.
        // Current known incarnations:
        //   FormulaParser.GetName()
        //   CellReference.parseSheetName() (here)
        //   AreaReference.separateAreaRefs()
        //   SheetNameFormatter.format() (inverse)

        StringBuilder sb = new StringBuilder(indexOfSheetNameDelimiter);

        for (int i = 1; i < lastQuotePos; i++)
        {
            // Note boundaries - skip outer quotes
            char ch = reference[i];
            if (ch != SPECIAL_NAME_DELIMITER)
            {
                sb.Append(ch);
                continue;
            }

            if (i + 1 < lastQuotePos && reference[i + 1] == SPECIAL_NAME_DELIMITER)
            {
                // two consecutive quotes is the escape sequence for a single one
                i++; // skip this and keep parsing the special name
                sb.Append(ch);
                continue;
            }

            throw new ArgumentException("Bad sheet name quote escaping: (" + reference + ")");
        }

        return sb.ToString();
    }
}