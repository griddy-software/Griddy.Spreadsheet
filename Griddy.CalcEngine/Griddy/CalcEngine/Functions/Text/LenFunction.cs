namespace Griddy.CalcEngine.Functions;

internal class LenFunction : Function
{
    public override string Name => "LEN";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("Invalid arguments");
        }
        string input = arguments[0]?.ToString() ?? string.Empty;
        return input.Length;
    }
}
