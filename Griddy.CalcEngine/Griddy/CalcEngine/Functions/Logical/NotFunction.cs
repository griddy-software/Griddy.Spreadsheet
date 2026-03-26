namespace Griddy.CalcEngine.Functions;

internal class NotFunction : Function
{
    public override string Name => "NOT";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("Invalid arguments");
        }

        bool value = Convert.ToBoolean(arguments[0]);
        return !value;
    }
}
