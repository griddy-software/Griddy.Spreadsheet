namespace Griddy.CalcEngine.Functions;

internal class OrFunction : Function
{
    public override string Name => "OR";

    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }

        // Perform OR operation
        bool result = false;
        foreach (var arg in arguments)
        {
            if (arg is bool boolValue)
            {
                result |= boolValue;
            }
            else
            {
                throw new ArgumentException("Invalid argument type");
            }
        }

        return result;
    }
}
