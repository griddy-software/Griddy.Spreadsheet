namespace Griddy.CalcEngine.Functions;

internal class FalseFunction : Function
{
    public override string Name => "FALSE";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        return false;
    }
}
