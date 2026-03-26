using System.Text;

namespace Griddy.CalcEngine.Functions;

internal class ConcatFunction : Function
{
    public override string Name => "CONCAT";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }
        StringBuilder sb = new StringBuilder();
        foreach (var arg in arguments)
        {
            if (arg is IEnumerable<object> enumerable)
            {
                foreach (var item in enumerable)
                {
                    if (item != null)
                    {
                        sb.Append(item.ToString());
                    }
                }
            }
            else
            {
                sb.Append(arg.ToString());
            }
        }
        return sb.ToString();
    }
}