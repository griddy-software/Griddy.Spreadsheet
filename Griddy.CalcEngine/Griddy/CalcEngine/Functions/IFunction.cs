namespace Griddy.CalcEngine.Functions;

internal interface IFunction
{
    /// <summary>
    /// Gets the name of the function.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Executes the function with the provided context and arguments.
    /// </summary>
    /// <param name="calcContext">The formula context.</param>
    /// <param name="arguments">The arguments for the function.</param>
    object? Execute(CalcContext calcContext, object[] arguments);
}
