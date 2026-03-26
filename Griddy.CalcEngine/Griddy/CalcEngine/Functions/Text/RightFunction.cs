namespace Griddy.CalcEngine.Functions;

internal class RightFunction : Function
{
    public override string Name => "RIGHT";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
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
        return input.Substring(input.Length - length, length);
    }
}
