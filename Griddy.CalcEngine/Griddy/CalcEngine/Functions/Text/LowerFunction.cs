namespace Griddy.CalcEngine.Functions;

internal class LowerFunction : Function
{
    public override string Name => "LOWER";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("LOWER function requires exactly 1 argument.");
        }
        string str = Convert.ToString(arguments[0]) ?? string.Empty;
        return str.ToLowerInvariant();
    }
}
