namespace Griddy.CalcEngine.Functions;

/// <summary>
/// Excel COLUMN([reference]). COLUMN() uses <see cref="CalcContext.FormulaColumn"/> (1-based, A=1).
/// </summary>
internal sealed class ColumnFunction : Function
{
    public override string Name => "COLUMN";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments is { Length: > 0 })
            return FormulaError.VALUE;

        if (calcContext.FormulaColumn is { } c)
            return c;

        return FormulaError.REF;
    }
}

/// <summary>
/// Excel COL() alias for COLUMN() in some contexts; here treated same as COLUMN().
/// </summary>
internal sealed class ColFunction : Function
{
    public override string Name => "COL";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments is { Length: > 0 })
            return FormulaError.VALUE;

        if (calcContext.FormulaColumn is { } c)
            return c;

        return FormulaError.REF;
    }
}
