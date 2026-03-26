using System.Text;
using System.Linq;

namespace Griddy.Spreadsheet;

public class RichString
{
    // 静态构造函数：注册编码提供程序以支持GB2312/GBK等编码
    static RichString()
    {
        // 在 .NET Core/.NET 5+ 中，需要注册 CodePagesEncodingProvider 才能使用某些编码
        try
        {
            // 先尝试加载程序集
            var assembly = System.Reflection.Assembly.Load("System.Text.Encoding.CodePages");
            var type = assembly.GetType("System.Text.CodePagesEncodingProvider");
            if (type != null)
            {
                var instanceProperty = type.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (instanceProperty != null)
                {
                    var instance = instanceProperty.GetValue(null) as EncodingProvider;
                    if (instance != null)
                    {
                        Encoding.RegisterProvider(instance);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to register CodePagesEncodingProvider: {ex.Message}");
        }
    }
    
    public enum FontStyle
    {
        Regular = 0x00,
        Bold = 0x01,
        Italic = 0x02,
        Underline = 0x04,
        Strikeout = 0x08,
        Superscript = 0x10,
        Subscript = 0x20
    }

    internal class Run
    {
        internal string Text = string.Empty;
        internal string? FontFamily;
        internal float? FontSize;
        internal Color? TextColor;
        internal Color? BackgroundColor;
        internal FontStyle FontStyle = FontStyle.Regular;
        internal Run() { }

        public override string ToString()
        {
            
            return $"Text: '{Text}', FontFamily: {FontFamily}, FontSize: {FontSize}, TextColor: {TextColor}, BackgroundColor: {BackgroundColor}, FontStyle: {FontStyle}";
        }
    }
    private List<Run> runs = new List<Run>();
    public RichString()
    {

    }
    public string Text => string.Concat(runs.Select(r => r.Text));

    public RichString Append(string text,
        string? fontFamily = null,
        float? fontSize = null,
        Color? textColor = null,
        Color? backgroundColor = null,
        FontStyle? fontStyle = FontStyle.Regular
    )
    {

        var run = new Run()
        {
            Text = text,
            FontFamily = fontFamily,
            FontSize = fontSize,
            TextColor = textColor,
            BackgroundColor = backgroundColor,
            FontStyle = fontStyle ?? FontStyle.Regular  // 修复：正确设置FontStyle
        };
        runs.Add(run);
        return this;
    }

    public string ToRtf()
    {
        // 构建RTF字体表和颜色表
        var fontFamilies = runs.Select(r => r.FontFamily ?? "Arial").Distinct().ToList();
        var colors = runs
            .SelectMany(r => new[] { r.TextColor, r.BackgroundColor })
            .Where(c => c.HasValue)
            .Select(c => c!.Value)
            .Distinct()
            .ToList();

        // 检测哪些字体名包含非ASCII字符，需要指定字符集
        var fontNeedsCharset = new Dictionary<string, bool>();
        
        foreach (var fontFamily in fontFamilies)
        {
            fontNeedsCharset[fontFamily] = ContainsNonAscii(fontFamily) || ContainsChinese(fontFamily);
        }

        var rtf = new System.Text.StringBuilder();
        rtf.Append(@"{\rtf1\ansi\ansicpg936"); // 添加代码页936（简体中文GBK）

        // 字体表
        rtf.Append(@"{\fonttbl");
        for (int i = 0; i < fontFamilies.Count; i++)
        {
            string fontFamily = fontFamilies[i];
            bool needsCharset = fontNeedsCharset[fontFamily];
            // 使用Unicode转义编码字体名（支持所有语言）
            string encodedFontName = EncodeRtfText(fontFamily, 0);
            
            if (needsCharset)
            {
                // 如果字体名包含非ASCII字符，指定字符集134（GB2312/GBK）
                // 注意：即使使用Unicode转义，也保留charset信息以兼容旧RTF阅读器
                rtf.Append($@"{{\f{i}\fcharset134 {encodedFontName};}}");
            }
            else
            {
                rtf.Append($@"{{\f{i} {encodedFontName};}}");
            }
        }
        rtf.Append("}");

        // 颜色表
        rtf.Append(@"{\colortbl ;");
        foreach (var color in colors)
        {
            rtf.Append($@"\red{color.R}\green{color.G}\blue{color.B};");
        }
        rtf.Append("}");

        rtf.Append(@"\pard");
        foreach (var run in runs)
        {
            // 字体
            int fontIndex = fontFamilies.IndexOf(run.FontFamily ?? "Arial");
            rtf.Append($@"\f{fontIndex}");

            // 字号
            if (run.FontSize.HasValue)
            {
                rtf.Append($@"\fs{(int)(run.FontSize.Value * 2)}");
            }

            // 字体样式
            if ((run.FontStyle & FontStyle.Bold) != 0)
                rtf.Append(@"\b ");
            else
                rtf.Append(@"\b0 ");

            if ((run.FontStyle & FontStyle.Italic) != 0)
                rtf.Append(@"\i ");
            else
                rtf.Append(@"\i0 ");

            if ((run.FontStyle & FontStyle.Underline) != 0)
                rtf.Append(@"\ul ");
            else
                rtf.Append(@"\ul0 ");

            if ((run.FontStyle & FontStyle.Strikeout) != 0)
                rtf.Append(@"\strike ");
            else
                rtf.Append(@"\strike0 ");

            if ((run.FontStyle & FontStyle.Superscript) != 0)
                rtf.Append(@"\super ");
            else if ((run.FontStyle & FontStyle.Subscript) != 0)
                rtf.Append(@"\sub ");
            else
                rtf.Append(@"\nosupersub ");

            // 前景色
            if (run.TextColor.HasValue)
            {
                int colorIndex = colors.IndexOf(run.TextColor.Value) + 1;
                rtf.Append($@"\cf{colorIndex}");
            }

            // 背景色
            if (run.BackgroundColor.HasValue)
            {
                int colorIndex = colors.IndexOf(run.BackgroundColor.Value) + 1;
                rtf.Append($@"\highlight{colorIndex}");
            }

            rtf.Append(' ');
            // 编码文本内容：使用Unicode转义序列，支持所有语言和表情符号
            string encodedText = EncodeRtfText(run.Text, 0);
            rtf.Append(encodedText);
        }
        rtf.Append(@" \par}");
        return rtf.ToString();
    }

    /// <summary>
    /// 检查字符串是否包含中文字符
    /// </summary>
    private static bool ContainsChinese(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
            
        foreach (char c in text)
        {
            // 检查是否在CJK统一汉字范围内
            if (c >= 0x4E00 && c <= 0x9FFF) // CJK统一汉字
                return true;
            if (c >= 0x3400 && c <= 0x4DBF) // CJK扩展A
                return true;
            if (c >= 0x20000 && c <= 0x2A6DF) // CJK扩展B
                return true;
            if (c >= 0x2A700 && c <= 0x2B73F) // CJK扩展C
                return true;
            if (c >= 0x2B740 && c <= 0x2B81F) // CJK扩展D
                return true;
            if (c >= 0xF900 && c <= 0xFAFF) // CJK兼容汉字
                return true;
        }
        return false;
    }

    /// <summary>
    /// 将文本编码为RTF格式（支持所有Unicode字符）
    /// 使用Unicode转义序列 \uXXXX? 格式，支持所有语言和表情符号
    /// ASCII字符直接输出，非ASCII字符使用Unicode转义
    /// </summary>
    private static string EncodeRtfText(string text, int charset)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var result = new StringBuilder();
        
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            
            // 处理RTF特殊字符
            if (c == '\\')
            {
                result.Append(@"\\");
            }
            else if (c == '{')
            {
                result.Append(@"\{");
            }
            else if (c == '}')
            {
                result.Append(@"\}");
            }
            else if (c <= 127)
            {
                // ASCII字符直接输出
                result.Append(c);
            }
            else
            {
                // 非ASCII字符使用Unicode转义序列
                int codePoint;
                
                // 检查是否是代理对（surrogate pair）
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    // 处理代理对：计算完整的Unicode码点
                    codePoint = char.ConvertToUtf32(c, text[i + 1]);
                    i++; // 跳过低代理
                }
                else
                {
                    // 普通Unicode字符
                    codePoint = (int)c;
                }
                
                // 使用Unicode转义序列 \uXXXX?
                // XXXX是Unicode码点的十进制（有符号16位），?是替代字符（用于旧RTF阅读器）
                if (codePoint > 32767)
                {
                    // 对于超出16位有符号范围的字符，使用低16位
                    result.Append($"\\u{codePoint & 0xFFFF}?");
                }
                else if (codePoint < -32767)
                {
                    // 理论上不应该出现负数码点
                    result.Append("?");
                }
                else
                {
                    // 标准范围内的Unicode字符
                    result.Append($"\\u{codePoint}?");
                }
            }
        }
        
        return result.ToString();
    }

    /// <summary>
    /// 检查字符串是否包含非ASCII字符
    /// </summary>
    private static bool ContainsNonAscii(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
            
        foreach (char c in text)
        {
            if (c > 127)
                return true;
        }
        return false;
    }

    //从rtf字符串中解析出富文本
    /// <summary>
    /// 从RTF字符串中解析出富文本内容，包括文本、字体、颜色等信息
    /// </summary>
    /// <param name="rtf">RTF格式字符串</param>
    /// <returns>解析后的RichString对象</returns>
    public static RichString FromRtf(string rtf)
    {
        var richString = new RichString();
        
        if (string.IsNullOrEmpty(rtf))
            return richString;

        try
        {
            // 1. 提取字体表
            var fontInfos = ExtractFontTable(rtf);
            
            // 2. 提取颜色表
            var colors = ExtractColorTable(rtf);
            
            // 3. 解析文档内容
            ParseDocumentContent(rtf, fontInfos, colors, richString);
        }
        catch (Exception ex)
        {
            // 如果解析失败，尝试提取纯文本
            string plainText = ExtractPlainText(rtf);
            if (!string.IsNullOrEmpty(plainText))
            {
                richString.Append(plainText);
            }
        }
        
        return richString;
    }

    // 字体信息，包含字体名和字符集
    private class FontInfo
    {
        public string Name { get; set; } = "Arial";
        public int Charset { get; set; } = 0; // 0 = ANSI, 134 = GB2312/GBK, etc.
    }

    /// <summary>
    /// 从RTF中提取字体表
    /// </summary>
    private static List<FontInfo> ExtractFontTable(string rtf)
    {
        var fontInfos = new List<FontInfo>();
        
        // 匹配字体表定义
        var fontTblMatch = System.Text.RegularExpressions.Regex.Match(
            rtf, 
            @"\\fonttbl\s*\{([^}]*)\}", 
            System.Text.RegularExpressions.RegexOptions.Singleline);
            
        if (!fontTblMatch.Success)
        {
            // 如果没有字体表，返回默认字体
            fontInfos.Add(new FontInfo { Name = "Arial", Charset = 0 });
            return fontInfos;
        }

        string fontTable = fontTblMatch.Groups[1].Value;
        
        // 匹配每个字体定义：{\f数字\其他控制字;字体名}
        var fontMatches = System.Text.RegularExpressions.Regex.Matches(
            fontTable, 
            @"\{\\f(\d+)([^;]*);\s*([^}]+?)\}");
            
        // 找到最大字体索引
        int maxIndex = -1;
        foreach (System.Text.RegularExpressions.Match match in fontMatches)
        {
            if (match.Groups.Count >= 2 && int.TryParse(match.Groups[1].Value, out int index))
            {
                if (index > maxIndex) maxIndex = index;
            }
        }
        
        // 创建足够大的列表
        if (maxIndex >= 0)
        {
            for (int i = 0; i <= maxIndex; i++)
            {
                fontInfos.Add(new FontInfo { Name = "Arial", Charset = 0 }); // 默认值
            }
        }
        else
        {
            fontInfos.Add(new FontInfo { Name = "Arial", Charset = 0 });
            return fontInfos;
        }
        
        // 填充字体信息
        foreach (System.Text.RegularExpressions.Match match in fontMatches)
        {
            if (match.Groups.Count >= 4)
            {
                if (int.TryParse(match.Groups[1].Value, out int fontIndex) && fontIndex < fontInfos.Count)
                {
                    int charset = 0;
                    // 从控制字部分提取字符集
                    string controlWords = match.Groups[2].Value;
                    var charsetMatch = System.Text.RegularExpressions.Regex.Match(controlWords, @"\\fcharset(\d+)");
                    if (charsetMatch.Success)
                    {
                        int.TryParse(charsetMatch.Groups[1].Value, out charset);
                    }
                    
                    string fontName = match.Groups[3].Value.Trim();
                    if (!string.IsNullOrEmpty(fontName))
                    {
                        // 处理十六进制编码的字体名（如中文）
                        fontName = DecodeHexCharacters(fontName, charset);
                        fontInfos[fontIndex] = new FontInfo { Name = fontName, Charset = charset };
                    }
                }
            }
        }
        
        return fontInfos;
    }

    /// <summary>
    /// 从RTF中提取颜色表
    /// </summary>
    private static List<Color> ExtractColorTable(string rtf)
    {
        var colors = new List<Color>();
        
        // 匹配颜色表定义
        var colorTblMatch = System.Text.RegularExpressions.Regex.Match(
            rtf, 
            @"\\colortbl\s*;\s*([^}]*)\}", 
            System.Text.RegularExpressions.RegexOptions.Singleline);
            
        if (!colorTblMatch.Success)
            return colors;

        string colorTable = colorTblMatch.Groups[1].Value;
        
        // 匹配每个颜色定义
        var colorMatches = System.Text.RegularExpressions.Regex.Matches(
            colorTable, 
            @"\\red(\d+)\\green(\d+)\\blue(\d+);");
            
        foreach (System.Text.RegularExpressions.Match match in colorMatches)
        {
            if (match.Groups.Count >= 4)
            {
                if (int.TryParse(match.Groups[1].Value, out int r) &&
                    int.TryParse(match.Groups[2].Value, out int g) &&
                    int.TryParse(match.Groups[3].Value, out int b))
                {
                    colors.Add(Color.FromArgb(r, g, b));
                }
            }
        }
        
        return colors;
    }

    /// <summary>
    /// 解析文档内容
    /// </summary>
    private static void ParseDocumentContent(string rtf, List<FontInfo> fontInfos, List<Color> colors, RichString richString)
    {
        // 找到 \pard 的位置（RichTextBox通常使用\pard开始正文）
        int pardIndex = rtf.IndexOf("\\pard");
        if (pardIndex < 0)
        {
            // 如果没有 \pard，尝试查找文档正文的开始
            // 跳过所有头部信息（字体表、颜色表等）
            int startIndex = 0;
            
            // 跳过字体表
            int fontTblIndex = rtf.IndexOf("\\fonttbl");
            if (fontTblIndex >= 0)
            {
                int fontTblClose = FindMatchingBrace(rtf, fontTblIndex + 8);
                if (fontTblClose >= 0) startIndex = fontTblClose + 1;
            }
            
            // 跳过颜色表
            int colorTblIndex = rtf.IndexOf("\\colortbl");
            if (colorTblIndex >= startIndex)
            {
                int colorTblClose = FindMatchingBrace(rtf, colorTblIndex + 9);
                if (colorTblClose >= 0) startIndex = colorTblClose + 1;
            }
            
            // 跳过其他头部信息（\generator, \viewkind, \uc0, \uc1等）
            while (startIndex < rtf.Length)
            {
                if (rtf[startIndex] == '{')
                {
                    int closeBrace = FindMatchingBrace(rtf, startIndex);
                    if (closeBrace >= 0)
                        startIndex = closeBrace + 1;
                    else
                        break;
                }
                else if (rtf[startIndex] == '\\')
                {
                    // 跳过控制字（包括\uc0, \uc1, \lang等）
                    int end = startIndex + 1;
                    while (end < rtf.Length && (char.IsLetterOrDigit(rtf[end]) || rtf[end] == '-' || rtf[end] == ' '))
                    {
                        if (rtf[end] == ' ' && end > startIndex + 1) break;
                        end++;
                    }
                    startIndex = end;
                }
                else if (rtf[startIndex] == '}' || char.IsWhiteSpace(rtf[startIndex]))
                {
                    startIndex++;
                }
                else
                {
                    // 遇到文本内容，标记为文档正文的开始位置
                    break;
                }
            }
            
            pardIndex = startIndex;
        }
        
        if (pardIndex < 0)
            return;
            
        // 找到文档的结束位置（最后一个 }）
        int lastBrace = rtf.LastIndexOf('}');
        if (lastBrace <= pardIndex)
            return;
            
        // 提取内容
        string content = rtf.Substring(pardIndex, lastBrace - pardIndex);
        
        // 移除开头的 \pard 和可能的空格，以及\uc0, \uc1等控制字
        if (content.StartsWith("\\pard"))
        {
            content = content.Substring(5);
        }
        
        // 移除开头的控制字（\uc0, \uc1, \lang等）
        content = System.Text.RegularExpressions.Regex.Replace(content, @"^\\uc\d+\s*", "");
        content = System.Text.RegularExpressions.Regex.Replace(content, @"^\\lang\d+\s*", "");
        content = content.TrimStart();
        
        // 解析文本运行
        ParseTextRuns(content, fontInfos, colors, richString);
    }
    
    /// <summary>
    /// 查找匹配的花括号
    /// </summary>
    private static int FindMatchingBrace(string text, int startIndex)
    {
        if (startIndex < 0 || startIndex >= text.Length || text[startIndex] != '{')
            return -1;
            
        int depth = 1;
        for (int i = startIndex + 1; i < text.Length; i++)
        {
            if (text[i] == '{')
                depth++;
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                    return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// 解析文本运行
    /// 基于 RtfDomParser 的设计理念：使用状态机解析，正确处理控制字、文本和空格
    /// 注意：C#的string类型是UTF-16编码的，所以解析后的字符串会自动是UTF-16格式
    /// </summary>
    private static void ParseTextRuns(string content, List<FontInfo> fontInfos, List<Color> colors, RichString richString)
    {
        string? currentFontFamily = null;
        int currentCharset = 0; // 当前字体的字符集，用于解码字节编码的文本
        float? currentFontSize = null;
        FontStyle currentFontStyle = FontStyle.Regular;
        Color? currentTextColor = null;
        
        StringBuilder currentText = new StringBuilder();
        
        int i = 0;
        while (i < content.Length)
        {
            if (content[i] == '\\' && i + 1 < content.Length)
            {
                // 检查是否是 Unicode 转义序列 \u（必须后面跟数字或负号）
                if (content[i + 1] == 'u' && i + 2 < content.Length && 
                    (char.IsDigit(content[i + 2]) || content[i + 2] == '-'))
                {
                    // 处理 Unicode 转义序列 \uXXXX?
                    i = ProcessUnicodeEscape(content, i, currentText);
                }
                // 检查是否是十六进制字节编码 \'
                else if (content[i + 1] == '\'')
                {
                    // 处理十六进制字符序列（可能是多字节字符，向后兼容）
                    i = ProcessHexBytes(content, i, currentCharset, currentText);
                }
                else
                {
                    // 处理控制字
                    i = ProcessControlWord(content, i, fontInfos, colors, 
                        ref currentFontFamily, ref currentCharset, ref currentFontSize, ref currentFontStyle, 
                        ref currentTextColor, currentText, richString);
                }
            }
            else if (content[i] == ' ' || content[i] == '\t')
            {
                // 空格和制表符作为文本内容的一部分（不要跳过）
                currentText.Append(content[i]);
                i++;
            }
            else if (content[i] == '\r' || content[i] == '\n')
            {
                // 换行符忽略（RTF使用\par表示段落）
                i++;
            }
            else if (content[i] == '{' || content[i] == '}')
            {
                // 花括号在RTF中有特殊含义，但在文本内容中应该被转义
                // 如果遇到未转义的花括号，可能是结构标记，跳过
                i++;
            }
            else
            {
                // 普通文本字符
                currentText.Append(content[i]);
                i++;
            }
        }
        
        // 添加最后一个文本段（不要 Trim，保留所有空格）
        if (currentText.Length > 0)
        {
            AddTextRun(currentText.ToString(), currentFontFamily, currentFontSize, 
                currentTextColor, null, currentFontStyle, richString);
        }
    }

    /// <summary>
    /// 处理Unicode转义序列 \uXXXX?
    /// 基于 RtfDomParser 的设计：正确处理有符号16位整数和代理对
    /// </summary>
    private static int ProcessUnicodeEscape(string content, int index, StringBuilder currentText)
    {
        // 格式: \uXXXX? 其中XXXX是Unicode码点的十进制，?是替代字符（可选）
        int i = index + 2; // 跳过 \u
        
        // 提取数字部分（可能为负数）
        StringBuilder number = new StringBuilder();
        bool isNegative = false;
        
        if (i < content.Length && content[i] == '-')
        {
            isNegative = true;
            i++;
        }
        
        while (i < content.Length && char.IsDigit(content[i]))
        {
            number.Append(content[i]);
            i++;
        }
        
        if (number.Length > 0)
        {
            if (int.TryParse(number.ToString(), out int codePoint))
            {
                if (isNegative)
                    codePoint = -codePoint;
                
                // RTF的\u转义使用有符号16位整数（-32768到32767）
                // 对于超出范围的字符，使用低16位（转换为无符号16位）
                if (codePoint < 0)
                {
                    // 负数码点，转换为无符号16位
                    codePoint = (codePoint & 0xFFFF);
                }
                else if (codePoint > 32767)
                {
                    // 超出16位有符号范围，使用低16位
                    codePoint = codePoint & 0xFFFF;
                }
                
                // 将Unicode码点转换为字符
                if (codePoint >= 0 && codePoint <= 0x10FFFF)
                {
                    try
                    {
                        // 处理超出BMP范围的字符（需要代理对）
                        if (codePoint >= 0x10000)
                        {
                            // 超出BMP范围，需要代理对
                            codePoint -= 0x10000;
                            int highSurrogate = 0xD800 + (codePoint >> 10);
                            int lowSurrogate = 0xDC00 + (codePoint & 0x3FF);
                            currentText.Append((char)highSurrogate);
                            currentText.Append((char)lowSurrogate);
                        }
                        else if (codePoint >= 0xD800 && codePoint <= 0xDFFF)
                        {
                            // 代理对范围，不应该单独出现，跳过
                        }
                        else
                        {
                            currentText.Append((char)codePoint);
                        }
                    }
                    catch
                    {
                        // 如果转换失败，跳过
                    }
                }
            }
        }
        
        // 跳过替代字符（如果存在）
        // RTF规范：\uXXXX? 其中?是替代字符，用于不支持Unicode的旧RTF阅读器
        // 替代字符?应该被跳过，除非它是文本内容的一部分
        if (i < content.Length && content[i] == '?')
        {
            // 检查?后面是否是控制字符或RTF特殊字符
            // 如果是，说明?可能是文本内容的一部分，不跳过
            // 否则，?是替代字符，应该跳过
            if (i + 1 >= content.Length || 
                (content[i + 1] != '\\' && content[i + 1] != '{' && content[i + 1] != '}' && 
                 content[i + 1] != ' ' && content[i + 1] != '\t' && content[i + 1] != '\r' && content[i + 1] != '\n'))
            {
                // ?后面不是控制字符或RTF特殊字符，可能是替代字符，跳过
                i++;
            }
            // 否则，?可能是文本内容的一部分，不跳过
        }
        
        return i;
    }
    
    /// <summary>
    /// 处理十六进制字节编码 \'XX（向后兼容）
    /// </summary>
    private static int ProcessHexBytes(string content, int index, int charset, StringBuilder currentText)
    {
        // 处理十六进制字符序列（可能是多字节字符）
        List<byte> hexBytes = new List<byte>();
        int j = index;
        
        // 收集连续的 \'XX 序列
        while (j < content.Length && content[j] == '\\' && j + 1 < content.Length && content[j + 1] == '\'')
        {
            if (j + 3 < content.Length)
            {
                string hex = content.Substring(j + 2, 2);
                try
                {
                    byte b = Convert.ToByte(hex, 16);
                    hexBytes.Add(b);
                    j += 4;
                }
                catch
                {
                    break;
                }
            }
            else
            {
                break;
            }
        }
        
        if (hexBytes.Count > 0)
        {
            // 使用适当的编码解码多字节字符
            string decoded = DecodeHexBytes(hexBytes.ToArray(), charset);
            currentText.Append(decoded);
            return j;
        }
        else
        {
            return index + 1;
        }
    }

    /// <summary>
    /// 处理RTF控制字
    /// 根据RTF规范，控制字格式为：\字母序列[可选数字参数][分隔符]
    /// 分隔符可以是：空格、制表符、换行符、或非字母数字字符
    /// </summary>
    private static int ProcessControlWord(string content, int index, List<FontInfo> fontInfos, List<Color> colors,
        ref string? fontFamily, ref int charset, ref float? fontSize, ref FontStyle fontStyle,
        ref Color? textColor, StringBuilder currentText, RichString richString)
    {
        int i = index + 1; // 跳过反斜杠
        
        // 提取控制字（字母序列）
        StringBuilder controlWord = new StringBuilder();
        while (i < content.Length && char.IsLetter(content[i]))
        {
            controlWord.Append(content[i]);
            i++;
        }
        
        string word = controlWord.ToString();
        
        // 提取参数（如果有）
        // RTF规范：参数是可选的，由可选的负号后跟数字组成
        StringBuilder parameter = new StringBuilder();
        if (i < content.Length && content[i] == '-')
        {
            parameter.Append(content[i]);
            i++;
        }
        while (i < content.Length && char.IsDigit(content[i]))
        {
            parameter.Append(content[i]);
            i++;
        }
        
        // 处理分隔符
        // RTF规范：控制字后可以跟分隔符（空格、制表符、换行符、或非字母数字字符）
        // 分隔符是可选的，但如果存在，应该被跳过
        // 注意：分隔符不是文本内容的一部分
        // 但根据 RtfDomParser 的设计，空格可能是文本的一部分，需要根据上下文判断
        if (i < content.Length)
        {
            char nextChar = content[i];
            // 如果是空格、制表符、换行符，跳过它们（它们是控制字的分隔符）
            if (nextChar == ' ' || nextChar == '\t' || nextChar == '\r' || nextChar == '\n')
            {
                i++;
            }
            // 如果是非字母数字字符（但不是RTF特殊字符），也跳过（作为分隔符）
            // 但如果是反斜杠、花括号等RTF特殊字符，不跳过（它们是下一个控制字的开始）
            else if (nextChar != '\\' && nextChar != '{' && nextChar != '}' && 
                     !char.IsLetterOrDigit(nextChar) && nextChar != '\'')
            {
                // 非字母数字字符作为分隔符，跳过
                i++;
            }
            // 否则，下一个字符可能是文本内容或下一个控制字，不跳过
        }
        
        // 处理不同的控制字
        switch (word)
        {
            case "f":
                if (int.TryParse(parameter.ToString(), out int fontIndex) && fontIndex < fontInfos.Count)
                {
                    // 添加之前的文本段
                    if (currentText.Length > 0)
                    {
                        AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                            textColor, null, fontStyle, richString);
                        currentText.Clear();
                    }
                    fontFamily = fontInfos[fontIndex].Name;
                    charset = fontInfos[fontIndex].Charset;
                }
                break;
                
            case "fs":
                if (int.TryParse(parameter.ToString(), out int fs))
                {
                    if (currentText.Length > 0)
                    {
                        AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                            textColor, null, fontStyle, richString);
                        currentText.Clear();
                    }
                    fontSize = fs / 2f; // RTF中字号是半磅单位
                }
                break;
                
            case "cf":
                if (int.TryParse(parameter.ToString(), out int cfIndex) && cfIndex > 0 && cfIndex <= colors.Count)
                {
                    if (currentText.Length > 0)
                    {
                        AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                            textColor, null, fontStyle, richString);
                        currentText.Clear();
                    }
                    textColor = colors[cfIndex - 1];
                }
                break;
                
            case "highlight":
                // 背景色处理（虽然当前实现中backgroundColor参数未使用，但保留以备将来使用）
                break;
                
            case "b":
                if (parameter.Length == 0 || parameter.ToString() != "0")
                    fontStyle |= FontStyle.Bold;
                else
                    fontStyle &= ~FontStyle.Bold;
                
                // 样式变化时添加当前文本段
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "i":
                if (parameter.Length == 0 || parameter.ToString() != "0")
                    fontStyle |= FontStyle.Italic;
                else
                    fontStyle &= ~FontStyle.Italic;
                
                // 样式变化时添加当前文本段
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "ul":
                if (parameter.Length == 0 || parameter.ToString() != "0")
                    fontStyle |= FontStyle.Underline;
                else
                    fontStyle &= ~FontStyle.Underline;
                
                // 样式变化时添加当前文本段
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "par":
                // 段落结束，添加当前文本段
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "strike":
                // 删除线样式（当前实现不使用，但需要识别以避免解析错误）
                if (parameter.Length == 0 || parameter.ToString() != "0")
                    fontStyle |= FontStyle.Strikeout;
                else
                    fontStyle &= ~FontStyle.Strikeout;
                
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "super":
                // 上标（当前实现不使用，但需要识别）
                fontStyle |= FontStyle.Superscript;
                fontStyle &= ~FontStyle.Subscript;
                
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "sub":
                // 下标（当前实现不使用，但需要识别）
                fontStyle |= FontStyle.Subscript;
                fontStyle &= ~FontStyle.Superscript;
                
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "nosupersub":
                // 取消上标/下标（当前实现不使用，但需要识别）
                fontStyle &= ~FontStyle.Superscript;
                fontStyle &= ~FontStyle.Subscript;
                
                if (currentText.Length > 0)
                {
                    AddTextRun(currentText.ToString(), fontFamily, fontSize, 
                        textColor, null, fontStyle, richString);
                    currentText.Clear();
                }
                break;
                
            case "uc":
            case "uc0":
            case "uc1":
            case "lang":
            case "deff":
            case "deflang":
            case "viewkind":
            case "generator":
            case "nouicompat":
                // 忽略这些控制字，它们不影响文本内容
                break;
                
            default:
                // 跳过未知控制字（可能是RichTextBox添加的额外控制字）
                break;
        }
        
        return i;
    }

    /// <summary>
    /// 解码十六进制字节数组为字符串（UTF-16）
    /// 注意：C#的string类型是UTF-16编码的，所以我们需要将字节序列正确解码为UTF-16字符串
    /// </summary>
    private static string DecodeHexBytes(byte[] bytes, int charset)
    {
        if (bytes == null || bytes.Length == 0)
            return string.Empty;

        // 根据字符集选择编码
        Encoding? encoding = GetEncoding(charset);
        
        if (encoding == null)
        {
            // 如果编码获取失败，尝试多种编码
            return TryDecodeWithMultipleEncodings(bytes, charset);
        }

        try
        {
            // 使用指定编码解码，结果会自动转换为UTF-16（因为C#的string是UTF-16）
            return encoding.GetString(bytes);
        }
        catch
        {
            // 如果解码失败，尝试其他编码
            return TryDecodeWithMultipleEncodings(bytes, charset);
        }
    }
    
    /// <summary>
    /// 尝试使用多种编码解码字节数组
    /// </summary>
    private static string TryDecodeWithMultipleEncodings(byte[] bytes, int charset)
    {
        // 根据charset尝试相应的编码
        var encodingsToTry = new List<Encoding>();
        
        switch (charset)
        {
            case 134: // GB2312/GBK
            case 136:
                // 优先尝试代码页936（GBK），然后尝试其他中文编码
                encodingsToTry.AddRange(new[] {
                    TryGetEncoding(936),      // 代码页936 (GBK) - 最常用
                    TryGetEncoding("GBK"),    // GBK编码名称
                    TryGetEncoding("GB2312"), // GB2312编码
                    TryGetEncoding("GB18030") // GB18030编码
                }.Where(e => e != null).Cast<Encoding>());
                break;
            case 128: // Shift-JIS (Japanese)
                encodingsToTry.AddRange(new[] {
                    TryGetEncoding("shift_jis"),
                    TryGetEncoding(932)
                }.Where(e => e != null).Cast<Encoding>());
                break;
            case 129: // Hangul (Korean)
                encodingsToTry.AddRange(new[] {
                    TryGetEncoding("euc-kr"),
                    TryGetEncoding(949)
                }.Where(e => e != null).Cast<Encoding>());
                break;
            case 204: // Windows-1251 (Cyrillic)
                encodingsToTry.AddRange(new[] {
                    TryGetEncoding("windows-1251"),
                    TryGetEncoding(1251)
                }.Where(e => e != null).Cast<Encoding>());
                break;
        }
        
        // 添加通用编码作为后备
        encodingsToTry.AddRange(new[] {
            TryGetEncoding("UTF-8"),
            TryGetEncoding("windows-1252"),
            Encoding.Default
        }.Where(e => e != null).Cast<Encoding>());
        
        // 尝试每种编码
        foreach (var encoding in encodingsToTry)
        {
            try
            {
                string result = encoding.GetString(bytes);
                // 检查结果是否包含有效的Unicode字符（不是替换字符）
                if (!result.Contains('\uFFFD')) // U+FFFD是替换字符
                {
                    return result;
                }
            }
            catch
            {
                // 继续尝试下一个编码
            }
        }
        
        // 如果所有编码都失败，不要直接转换为字符（会导致乱码）
        // 返回空字符串，或者尝试使用 Encoding.Default（系统默认编码）
        try
        {
            // 最后尝试使用系统默认编码
            if (Encoding.Default != null)
            {
                string result = Encoding.Default.GetString(bytes);
                if (!result.Contains('\uFFFD'))
                {
                    return result;
                }
            }
        }
        catch
        {
            // 忽略
        }
        
        // 如果所有方法都失败，返回空字符串（而不是乱码）
        return string.Empty;
    }
    
    /// <summary>
    /// 尝试获取编码，失败返回null
    /// </summary>
    private static Encoding? TryGetEncoding(string name)
    {
        try
        {
            return Encoding.GetEncoding(name);
        }
        catch
        {
            return null;
        }
    }
    
    /// <summary>
    /// 尝试获取编码，失败返回null
    /// </summary>
    private static Encoding? TryGetEncoding(int codePage)
    {
        try
        {
            return Encoding.GetEncoding(codePage);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 根据字符集代码获取编码（用于解析字节编码的RTF）
    /// 返回的Encoding用于将字节序列解码为UTF-16字符串（C#的string类型）
    /// </summary>
    private static Encoding? GetEncoding(int charset)
    {
        try
        {
            switch (charset)
            {
                case 134: // GB2312/GBK
                    // 优先使用代码页936（GBK），这在Windows上通常可以直接使用
                    try
                    {
                        return Encoding.GetEncoding(936); // 代码页936 (GBK)
                    }
                    catch
                    {
                        try
                        {
                            return Encoding.GetEncoding("GB2312");
                        }
                        catch
                        {
                            try
                            {
                                return Encoding.GetEncoding("GBK");
                            }
                            catch
                            {
                                // 如果所有方法都失败，返回null，让TryDecodeWithMultipleEncodings处理
                                return null;
                            }
                        }
                    }
                case 136: // GBK
                    try
                    {
                        return Encoding.GetEncoding(936); // 代码页936
                    }
                    catch
                    {
                        try
                        {
                            return Encoding.GetEncoding("GB2312");
                        }
                        catch
                        {
                            return Encoding.Default;
                        }
                    }
                case 128: // Shift-JIS (Japanese)
                    try
                    {
                        return Encoding.GetEncoding("shift_jis");
                    }
                    catch
                    {
                        try
                        {
                            return Encoding.GetEncoding(932); // 代码页932
                        }
                        catch
                        {
                            return Encoding.Default;
                        }
                    }
                case 129: // Hangul (Korean)
                    try
                    {
                        return Encoding.GetEncoding("euc-kr");
                    }
                    catch
                    {
                        try
                        {
                            return Encoding.GetEncoding(949); // 代码页949
                        }
                        catch
                        {
                            return Encoding.Default;
                        }
                    }
                case 238: // Windows-1250 (Central European)
                    try
                    {
                        return Encoding.GetEncoding("windows-1250");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1250);
                    }
                case 204: // Windows-1251 (Cyrillic)
                    try
                    {
                        return Encoding.GetEncoding("windows-1251");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1251);
                    }
                case 161: // Windows-1253 (Greek)
                    try
                    {
                        return Encoding.GetEncoding("windows-1253");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1253);
                    }
                case 162: // Windows-1254 (Turkish)
                    try
                    {
                        return Encoding.GetEncoding("windows-1254");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1254);
                    }
                case 177: // Windows-1255 (Hebrew)
                    try
                    {
                        return Encoding.GetEncoding("windows-1255");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1255);
                    }
                case 178: // Windows-1256 (Arabic)
                    try
                    {
                        return Encoding.GetEncoding("windows-1256");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1256);
                    }
                case 186: // Windows-1257 (Baltic)
                    try
                    {
                        return Encoding.GetEncoding("windows-1257");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1257);
                    }
                case 163: // Windows-1258 (Vietnamese)
                    try
                    {
                        return Encoding.GetEncoding("windows-1258");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1258);
                    }
                case 0:   // ANSI (Windows-1252)
                default:
                    try
                    {
                        return Encoding.GetEncoding("windows-1252");
                    }
                    catch
                    {
                        return Encoding.GetEncoding(1252);
                    }
            }
        }
        catch
        {
            // 如果所有编码都失败，返回默认编码
            return Encoding.Default;
        }
    }

    /// <summary>
    /// 解码十六进制字符
    /// </summary>
    private static string DecodeHexCharacters(string text, int charset = 0)
    {
        var hexBytes = new List<byte>();
        var result = new StringBuilder();
        int i = 0;
        
        while (i < text.Length)
        {
            if (text[i] == '\\' && i + 1 < text.Length)
            {
                // 优先处理 Unicode 转义序列 \u
                if (text[i + 1] == 'u')
                {
                    // 如果收集了字节，先解码它们
                    if (hexBytes.Count > 0)
                    {
                        result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
                        hexBytes.Clear();
                    }
                    
                    // 处理 Unicode 转义
                    int newIndex = ProcessUnicodeEscapeInString(text, i, result);
                    i = newIndex;
                }
                // 处理十六进制字节编码 \'
                else if (text[i + 1] == '\'')
                {
                    if (i + 3 < text.Length)
                    {
                        string hex = text.Substring(i + 2, 2);
                        try
                        {
                            byte b = Convert.ToByte(hex, 16);
                            hexBytes.Add(b);
                            i += 4;
                            continue;
                        }
                        catch
                        {
                            // 如果收集了字节，先解码它们
                            if (hexBytes.Count > 0)
                            {
                                result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
                                hexBytes.Clear();
                            }
                            result.Append(text[i]);
                            i++;
                        }
                    }
                    else
                    {
                        if (hexBytes.Count > 0)
                        {
                            result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
                            hexBytes.Clear();
                        }
                        result.Append(text[i]);
                        i++;
                    }
                }
                else
                {
                    // 如果收集了字节，先解码它们
                    if (hexBytes.Count > 0)
                    {
                        result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
                        hexBytes.Clear();
                    }
                    result.Append(text[i]);
                    i++;
                }
            }
            else
            {
                // 如果收集了字节，先解码它们
                if (hexBytes.Count > 0)
                {
                    result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
                    hexBytes.Clear();
                }
                result.Append(text[i]);
                i++;
            }
        }
        
        // 处理剩余的字节
        if (hexBytes.Count > 0)
        {
            result.Append(DecodeHexBytes(hexBytes.ToArray(), charset));
        }
        
        return result.ToString();
    }
    
    /// <summary>
    /// 在字符串中处理Unicode转义序列（用于DecodeHexCharacters）
    /// </summary>
    private static int ProcessUnicodeEscapeInString(string text, int index, StringBuilder result)
    {
        // 格式: \uXXXX? 其中XXXX是Unicode码点的十进制，?是替代字符（可选）
        int i = index + 2; // 跳过 \u
        
        // 提取数字部分（可能为负数）
        StringBuilder number = new StringBuilder();
        bool isNegative = false;
        
        if (i < text.Length && text[i] == '-')
        {
            isNegative = true;
            i++;
        }
        
        while (i < text.Length && char.IsDigit(text[i]))
        {
            number.Append(text[i]);
            i++;
        }
        
        if (number.Length > 0)
        {
            if (int.TryParse(number.ToString(), out int codePoint))
            {
                if (isNegative)
                    codePoint = -codePoint;
                
                // RTF的\u转义使用有符号16位整数（-32767到32767）
                // 对于超出范围的字符，使用低16位
                if (codePoint < 0)
                {
                    // 负数码点，转换为无符号16位
                    codePoint = (codePoint & 0xFFFF);
                }
                else if (codePoint > 32767)
                {
                    // 超出16位有符号范围，使用低16位
                    codePoint = codePoint & 0xFFFF;
                }
                
                // 将Unicode码点转换为字符
                if (codePoint >= 0 && codePoint <= 0x10FFFF)
                {
                    try
                    {
                        // 处理代理对范围
                        if (codePoint >= 0x10000)
                        {
                            // 超出BMP范围，需要代理对
                            codePoint -= 0x10000;
                            int highSurrogate = 0xD800 + (codePoint >> 10);
                            int lowSurrogate = 0xDC00 + (codePoint & 0x3FF);
                            result.Append((char)highSurrogate);
                            result.Append((char)lowSurrogate);
                        }
                        else if (codePoint >= 0xD800 && codePoint <= 0xDFFF)
                        {
                            // 代理对范围，不应该单独出现，跳过
                        }
                        else
                        {
                            result.Append((char)codePoint);
                        }
                    }
                    catch
                    {
                        // 如果转换失败，跳过
                    }
                }
            }
        }
        
        // 跳过替代字符（如果存在）
        // 在ToRtf中我们使用了 \uXXXX? 格式，其中?是字面的?字符作为替代字符
        if (i < text.Length && text[i] == '?')
        {
            i++; // 跳过替代字符 ?
        }
        
        return i;
    }

    /// <summary>
    /// 添加文本运行到RichString
    /// 基于 RtfDomParser 的设计：保留所有文本内容，包括空格
    /// </summary>
    private static void AddTextRun(string text, string? fontFamily, float? fontSize, 
        Color? textColor, Color? backgroundColor, FontStyle fontStyle, RichString richString)
    {
        if (!string.IsNullOrEmpty(text))
        {
            // 处理转义字符（RTF转义序列）
            text = text.Replace(@"\\", @"\")
                      .Replace(@"\{", "{")
                      .Replace(@"\}", "}");
            
            // 不要 Trim！保留所有空格，因为空格可能是文本的一部分
            // 只有在文本完全为空时才不添加
            if (text.Length > 0)
            {
                richString.Append(text, fontFamily, fontSize, textColor, backgroundColor, fontStyle);
            }
        }
    }

    /// <summary>
    /// 提取纯文本作为后备方案
    /// </summary>
    private static string ExtractPlainText(string rtf)
    {
        // 移除所有RTF控制字和花括号，保留文本内容
        string plainText = System.Text.RegularExpressions.Regex.Replace(
            rtf, 
            @"\\[a-z]+\-?\d*\s?|[\{\}]", 
            "");
            
        // 处理十六进制字符
        plainText = DecodeHexCharacters(plainText);
            
        return plainText.Trim();
    }

    public override string ToString()
    {
        return string.Join("\n", runs.Select(r => r.ToString()));
    }
}