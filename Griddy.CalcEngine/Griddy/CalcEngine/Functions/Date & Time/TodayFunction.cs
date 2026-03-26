namespace Griddy.CalcEngine.Functions;

internal class TodayFunction : Function
{
    public override string Name => "TODAY";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        return DateTime.Today;
    }
}
