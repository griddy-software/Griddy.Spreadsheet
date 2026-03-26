namespace Griddy.CalcEngine.Functions;

internal class UpperFunction : Function
{
    public override string Name => "UPPER";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("UPPER function requires exactly 1 argument.");
        }
        string str = Convert.ToString(arguments[0]) ?? string.Empty;
        return str.ToUpperInvariant();
    }
}
