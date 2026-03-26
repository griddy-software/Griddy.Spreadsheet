namespace Griddy.CalcEngine.Functions;

/// <summary>
/// this function removes all leading and trailing spaces from a text string.
/// </summary>
internal class TrimFunction : Function
{
    public override string Name => "TRIM";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0 || arguments[0] == null)
        {
            return string.Empty;
        }
        string input = Convert.ToString(arguments[0]) ?? string.Empty;
        return input.Trim();
    }
}

