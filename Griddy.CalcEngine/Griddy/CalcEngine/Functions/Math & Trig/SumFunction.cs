namespace Griddy.CalcEngine.Functions;

internal class SumFunction : Function
{
    public override string Name => "SUM";

    protected override object ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0)
        {
            throw new ArgumentException("Invalid arguments");
        }
        double sum = 0;
        foreach (var argument in arguments)
        {
            if (argument is IEnumerable<object> list)
            {
                sum += SumEnumerable(list);
            }
            else
            {
                sum += Convert.ToDouble(argument);
            }
        }
        return sum;
    }

    private double SumEnumerable(IEnumerable<object> items)
    {
        double sum = 0;
        foreach (var item in items)
        {
            if (item is IEnumerable<object> sublist)
            {
                sum += SumEnumerable(sublist);
            }
            else
            {
                sum += Convert.ToDouble(item);
            }
        }
        return sum;
    }
}
