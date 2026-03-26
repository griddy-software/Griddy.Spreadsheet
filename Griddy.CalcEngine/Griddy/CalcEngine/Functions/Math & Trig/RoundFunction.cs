namespace Griddy.CalcEngine.Functions;

internal class RoundFunction : Function
{
    public override string Name => "ROUND";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
            throw new ArgumentException("Invalid arguments");

        if (arguments[0] is not double value)
            throw new ArgumentException("Invalid argument type");

        int decimals = 0;
        if (arguments.Length > 1 && arguments[1] is int)
            decimals = (int)arguments[1];

        return Math.Round(value, decimals);
    }
}
