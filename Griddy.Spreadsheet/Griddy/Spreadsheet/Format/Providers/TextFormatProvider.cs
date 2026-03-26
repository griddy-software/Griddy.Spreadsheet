namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 文本格式化器，处理文本格式（@）
/// </summary>
internal class TextFormatProvider : IFormatProvider
{
    public string Format(object? value, string formatCode)
    {
        return value?.ToString() ?? string.Empty;
    }
}

