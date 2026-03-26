namespace Griddy.CalcEngine.Functions;

internal class VlookupFunction : Function
{
    public override string Name => "VLOOKUP";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 4)
        {
            throw new ArgumentException("Invalid arguments");
        }

        string lookupValue = arguments[0]?.ToString() ?? throw new ArgumentException("Invalid lookup value");
        string tableArray = arguments[1]?.ToString() ?? throw new ArgumentException("Invalid table array");
        int colIndexNum = Convert.ToInt32(arguments[2]);
        bool rangeLookup = Convert.ToBoolean(arguments[3]);

        // Implement VLOOKUP logic here
        throw new NotImplementedException();
    }
}
