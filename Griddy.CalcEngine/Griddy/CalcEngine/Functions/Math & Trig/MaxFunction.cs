namespace Griddy.CalcEngine.Functions;

internal class MaxFunction : Function
{
    public override string Name => "MAX";

    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }

        return arguments.Max(Convert.ToDouble);
    }
}
