namespace Griddy.Spreadsheet.Format;

internal class NumberFormatter
{
    private readonly string _formatCode;
    private readonly FormatProviderFactory.FormatType _formatType;
    private readonly IFormatProvider _formatProvider;

    public NumberFormatter(string formatCode)
    {
        _formatCode = formatCode ?? throw new ArgumentNullException(nameof(formatCode));
        _formatType = FormatProviderFactory.DetermineFormatType(formatCode);
        _formatProvider = FormatProviderFactory.GetProvider(_formatType);
    }

    /// <summary>
    /// 格式化值
    /// </summary>
    public string Format(object? value)
    {
        if (value == null || value is DBNull)
        {
            return string.Empty;
        }

        return _formatProvider.Format(value, _formatCode);
    }
}
