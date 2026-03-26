namespace Griddy.CalcEngine.Functions;

internal class TrueFunction : Function
{
    public override string Name => "TRUE";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        return true;
    }
}
