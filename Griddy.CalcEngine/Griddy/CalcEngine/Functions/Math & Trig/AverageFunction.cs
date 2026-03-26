namespace Griddy.CalcEngine.Functions;

internal class AverageFunction : Function
{
    public override string Name => "AVERAGE";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }
        return arguments.Average(Convert.ToDouble);
    }
}
