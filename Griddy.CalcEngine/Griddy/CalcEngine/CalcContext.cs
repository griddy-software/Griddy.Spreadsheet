namespace Griddy.CalcEngine;

/// <summary>
/// Evaluation context for functions that depend on where the formula is entered (e.g. ROW(), COLUMN()).
/// Row and column are 1-based (Excel convention).
/// </summary>
internal sealed class CalcContext
{
    /// <summary>1-based row of the cell containing the formula, when known.</summary>
    public int? FormulaRow { get; init; }

    /// <summary>1-based column index (A = 1), when known.</summary>
    public int? FormulaColumn { get; init; }

    public static CalcContext None { get; } = new CalcContext();

    public static CalcContext ForCell(int formulaRow1Based, int formulaColumn1Based) =>
        new CalcContext { FormulaRow = formulaRow1Based, FormulaColumn = formulaColumn1Based };
}
