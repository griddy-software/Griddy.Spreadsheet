namespace Griddy.CalcEngine.Functions;

internal class ScanFunction : Function
{
    public override string Name => "SCAN";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        
        if (arguments == null || arguments.Length != 3)
        {
            throw new ArgumentException("Invalid arguments");
        }
        string searchText = arguments[0]?.ToString() ?? string.Empty;
        string withinText = arguments[1]?.ToString() ?? string.Empty;
        bool matchCase = false;
        if (arguments[2] is bool boolArg)
        {
            matchCase = boolArg;
        }
        else if (arguments[2] is string strArg && bool.TryParse(strArg, out bool parsedBool))
        {
            matchCase = parsedBool;
        }
        else
        {
            throw new ArgumentException("Invalid matchCase argument");
        }
        StringComparison comparisonType = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        int index = withinText.IndexOf(searchText, comparisonType);
        return index >= 0 ? index + 1 : 0; // Convert to 1-based index

    }
}
