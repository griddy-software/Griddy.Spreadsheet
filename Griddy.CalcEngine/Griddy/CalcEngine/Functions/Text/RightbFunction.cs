using System.Text;

namespace Griddy.CalcEngine.Functions;

internal class RightbFunction : Function
{
    public override string Name => "RIGHTB";
    protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("Invalid arguments");
        }
        string input = arguments[0]?.ToString() ?? string.Empty;
        if (!int.TryParse(arguments[1]?.ToString(), out int byteLength) || byteLength < 0)
        {
            throw new ArgumentException("Invalid byte length argument");
        }
        // GBK Encoding
        Encoding encoding = Encoding.GetEncoding(936);
        byte[] inputBytes = encoding.GetBytes(input);
        if (byteLength > inputBytes.Length)
        {
            byteLength = inputBytes.Length;
        }
        // Find the maximum number of bytes that form complete characters
        int actualByteLength = byteLength;
        while (actualByteLength > 0 && !IsCompleteCharacter(inputBytes, inputBytes.Length - actualByteLength, actualByteLength, encoding))
        {
            actualByteLength--;
        }
        return encoding.GetString(inputBytes, inputBytes.Length - actualByteLength, actualByteLength);
    }
    private bool IsCompleteCharacter(byte[] bytes, int startIndex, int length, Encoding encoding)
    {
        try
        {
            encoding.GetString(bytes, startIndex, length);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
