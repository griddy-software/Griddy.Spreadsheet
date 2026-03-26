namespace Griddy.CalcEngine.Functions;

internal class XorFunction : Function
{
    public override string Name => "XOR";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("Invalid arguments");
        }

        bool value1 = Convert.ToBoolean(arguments[0]);
        bool value2 = Convert.ToBoolean(arguments[1]);
        return value1 ^ value2;
    }
}
