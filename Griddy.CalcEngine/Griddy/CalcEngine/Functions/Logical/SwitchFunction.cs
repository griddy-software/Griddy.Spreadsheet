namespace Griddy.CalcEngine.Functions;

internal class SwitchFunction : Function
{
    public override string Name => "SWITCH";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length < 3)
        {
            throw new ArgumentException("SWITCH function requires at least 3 arguments: expression, value1, result1, [value2, result2, ...], [defaultResult]");
        }
        var expression = arguments[0];
        int pairsCount = (arguments.Length - 1) / 2;
        for (int i = 0; i < pairsCount; i++)
        {
            var value = arguments[1 + i * 2];
            var result = arguments[2 + i * 2];
            if (Equals(expression, value))
            {
                return result;
            }
        }
        // Check for default result
        if (arguments.Length % 2 == 0)
        {
            return arguments[arguments.Length - 1];
        }
        return null;

    }
}
