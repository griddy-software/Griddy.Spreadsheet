namespace Griddy.CalcEngine.Functions;

internal class PIFunction : Function
{
    public override string Name => "PI";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        return Math.PI;
    }
}
