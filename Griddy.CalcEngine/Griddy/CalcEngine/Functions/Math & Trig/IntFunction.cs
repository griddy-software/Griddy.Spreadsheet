namespace Griddy.CalcEngine.Functions;

internal class IntFunction : Function
{
    public override string Name => "INT";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("Invalid arguments");
        }

        var arg = arguments[0];
        return arg switch
        {
            float f => float.Truncate(f),
            double d => double.Truncate(d),
            decimal m => decimal.Truncate(m),
            int i => i, // 整数直接返回
            long l => l, // 整数直接返回
            short s => s, // 整数直接返回

            _ => throw new ArgumentException("INT函数参数类型必须为数值类型")
        };
    }
}