namespace Griddy.CalcEngine.Functions;

internal class IferrorFunction : Function
{
    public override string Name => "IFERROR";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("Invalid arguments");
        }

        object? result = arguments[0];
        object? fallback = arguments[1];
        

        return (result is not Exception) ? result : fallback;
    }
}
