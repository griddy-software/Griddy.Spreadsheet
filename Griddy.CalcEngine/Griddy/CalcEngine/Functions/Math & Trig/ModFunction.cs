namespace Griddy.CalcEngine.Functions;

/// <summary>
/// Excel MOD(number, divisor): n - divisor * INT(n/divisor), where INT is toward -infinity (Floor).
/// </summary>
internal sealed class ModFunction : Function
{
    public override string Name => "MOD";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments is null || arguments.Length != 2)
            return FormulaError.VALUE;

        double n;
        double d;
        try
        {
            n = Convert.ToDouble(arguments[0]);
            d = Convert.ToDouble(arguments[1]);
        }
        catch
        {
            return FormulaError.VALUE;
        }

        if (double.IsNaN(n) || double.IsNaN(d) || double.IsInfinity(n) || double.IsInfinity(d))
            return FormulaError.NUM;

        if (Math.Abs(d) < 1e-15)
            return FormulaError.DIV0;

        // Excel: n - d * INT(n/d), INT = floor toward -infinity for doubles
        return n - d * Math.Floor(n / d);
    }
}
