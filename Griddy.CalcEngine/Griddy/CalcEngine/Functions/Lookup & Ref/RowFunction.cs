namespace Griddy.CalcEngine.Functions;

/// <summary>
/// Excel ROW([reference]). Reference form is not fully supported; ROW() uses <see cref="CalcContext.FormulaRow"/>.
/// </summary>
internal sealed class RowFunction : Function
{
    public override string Name => "ROW";

    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments is { Length: > 0 })
        {
            // Full reference handling (ROW(A5), ROW(A1:C3)) requires address metadata; not available from evaluated values.
            return FormulaError.VALUE;
        }

        if (calcContext.FormulaRow is { } r)
            return r;

        return FormulaError.REF;
    }
}
