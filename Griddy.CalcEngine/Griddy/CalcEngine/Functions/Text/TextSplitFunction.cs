namespace Griddy.CalcEngine.Functions;

internal class TextSplitFunction : Function
{
    public override string Name => "TEXTSPLIT";
    protected override object? ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length < 2)
        {
            throw new ArgumentException("TEXTSPLIT function requires at least 2 arguments: the text to split and the delimiter.");
        }
        string text = Convert.ToString(arguments[0]) ?? string.Empty;
        string delimiter = Convert.ToString(arguments[1]) ?? string.Empty;
        if (string.IsNullOrEmpty(delimiter))
        {
            throw new ArgumentException("Delimiter cannot be null or empty.");
        }
        var splitResult = text.Split(new string[] { delimiter }, StringSplitOptions.None);
        return splitResult;
    }
}
