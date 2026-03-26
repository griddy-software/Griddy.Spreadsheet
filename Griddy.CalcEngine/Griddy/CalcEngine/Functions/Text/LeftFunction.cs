namespace Griddy.CalcEngine.Functions;

internal class LeftFunction : Function
{
    public override string Name => "LEFT";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("Invalid arguments");
        }
        string input = arguments[0]?.ToString() ?? string.Empty;
        if (!int.TryParse(arguments[1]?.ToString(), out int length) || length < 0)
        {
            throw new ArgumentException("Invalid length argument");
        }
        if (length > input.Length)
        {
            length = input.Length;
        }
        return input.Substring(0, length);
    }

}
