namespace Griddy.CalcEngine.Functions;

internal class IfsFunction : Function
{
    public override string Name => "IFS";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length % 2 != 0 || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }
        for (int i = 0; i < arguments.Length; i += 2)
        {
            bool condition;
            try
            {
                condition = Convert.ToBoolean(arguments[i]);
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Invalid condition at argument index {i}: {ex.Message}");
            }
            if (condition)
            {
                return arguments[i + 1];
            }
        }
        throw new ArgumentException("No conditions were met");
    }
}
