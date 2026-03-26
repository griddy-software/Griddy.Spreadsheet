namespace Griddy.CalcEngine;

public abstract class FormulaEngine : ICalculateEngine
{
    public bool IsValidFormula(string expression)
    {
        throw new NotImplementedException();
    }

    public bool IsValidFormual(string expression, out int instructionId)
    {
        throw new NotImplementedException();
    }

    public object? Evaluate(string expression)
    {
        throw new NotImplementedException();
    }
}