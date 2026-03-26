using System.Text;

namespace Griddy.CalcEngine.Functions;

internal class LenbFunction : Function
{
    public override string Name => "LENB";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 1)
        {
            throw new ArgumentException("Invalid arguments");
        }
        string input = arguments[0]?.ToString() ?? string.Empty;
        if(input == string.Empty) { return 0; }

        // GBK Encoding
        Encoding encoding = Encoding.GetEncoding(936);
        byte[] inputBytes = encoding.GetBytes(input);
        return inputBytes.Length;
    }
}
