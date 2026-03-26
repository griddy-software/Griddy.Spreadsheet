using Griddy.CalcEngine.Functions;

namespace Griddy.CalcEngine;

internal class FunctionManager
{
    private static readonly Dictionary<string, Function> functions = new();

    public FunctionManager()
    {
    }

    public static void RegisterFunction(Function function)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (functions.ContainsKey(function.Name))
        {
            throw new ArgumentException($"Function '{function.Name}' is already registered.");
        }
        functions.Add(function.Name, function);
    }

    public static void UnregisterFunction(string name)
    {
        functions.Remove(name);
    }

    internal static Function? GetFunction(string name)
    {
        return functions.TryGetValue(name, out var function) ? function : null;
    }
}
