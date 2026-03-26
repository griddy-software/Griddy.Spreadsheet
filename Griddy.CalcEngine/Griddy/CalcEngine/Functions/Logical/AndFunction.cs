namespace Griddy.CalcEngine.Functions;

internal class AndFunction : Function
{
    public override string Name => "AND";

    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }

        // Perform AND operation
        bool result = true;
        foreach (var arg in arguments)
        {
            if (arg is bool boolValue)
            {
                result &= boolValue;
            }
            else
            {
                throw new ArgumentException("Invalid argument type");
            }
        }

        return result;
    }
}
