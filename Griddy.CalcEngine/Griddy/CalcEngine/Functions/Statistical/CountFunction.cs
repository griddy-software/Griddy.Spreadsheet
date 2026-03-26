namespace Griddy.CalcEngine.Functions;

internal class CountFunction : Function
{
    public override string Name => "COUNT";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }
        int count = 0;
        foreach (var arg in arguments)
        {
            if (arg != null)
            {
                count++;
            }
        }
        return count;
    }
}
