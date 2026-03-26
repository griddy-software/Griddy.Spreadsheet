using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Griddy.CalcEngine.Functions;

/// <summary>
/// this function removes all non-printable characters from a text string.
/// </summary>
internal class CleanFunction : Function
{
    public override string Name => "CLEAN";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length == 0 || arguments[0] == null)
        {
            return string.Empty;
        }
        string input = Convert.ToString(arguments[0]) ?? string.Empty;
        StringBuilder output = new StringBuilder();
        foreach (char c in input)
        {
            // ASCII control characters are in the range 0-31 and 127
            if ((c >= 32 && c <= 126) || c == '\n' || c == '\r' || c == '\t')
            {
                output.Append(c);
            }
        }
        return output.ToString();
    }
}
