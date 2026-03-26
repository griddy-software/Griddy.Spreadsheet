namespace Griddy.CalcEngine;

public interface ICalculateEngine
{
    public object? Evaluate(string expression);
}