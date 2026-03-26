namespace Griddy.CalcEngine.Functions;

internal class MakeArrayFunction : Function
{
    public override string Name => "MAKEARRAY";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        return arguments ?? null;
    }
}
