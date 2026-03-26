namespace Griddy.CalcEngine.Functions;

internal class ExactFunction : Function
{
    public override string Name => "EXACT";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("EXACT function requires exactly 2 arguments.");
        }
        string str1 = Convert.ToString(arguments[0]) ?? string.Empty;
        string str2 = Convert.ToString(arguments[1]) ?? string.Empty;
        return string.Equals(str1, str2, StringComparison.Ordinal);
    }
}
