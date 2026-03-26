namespace Griddy.CalcEngine.Functions;

internal class RandFunction : Function
{
    public override string Name => "RAND";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? args)
    {
        Random rand = new Random();
        return rand.NextDouble();
    }
}
