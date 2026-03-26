namespace Griddy.CalcEngine.Functions;

internal class AbsFunction : Function
{
    public override string Name => "ABS";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }

        return Math.Abs(Convert.ToDouble(arguments[0]));
    }
}