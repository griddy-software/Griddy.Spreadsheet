using System.Text;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Griddy.Forms;

#region Layout Information Structures

/// <summary>
/// 文本运行信息 - 表示一行内具有相同样式的文本段
/// 参考 WPF Run、HTML span 的设计
/// 文本内容和颜色都从 SourceInline 中获取，不重复存储
/// </summary>
struct RunInfo
{
    public float StartX; // 在行内的起始X坐标
    public float Width; // 文本宽度

    // 字体信息
    public string FontFamily;
    public float FontSize;
    public FontStyle FontStyle;

    // 引用到 Markdig AST（文本和颜色从 SourceInline 中获取）
    public Inline? SourceInline;

    // 在行内的字符位置
    public int StartCharIndex; // 在行内的起始字符索引
    public int EndCharIndex; // 在行内的结束字符索引

    // 存储代码块行的文本（当 SourceInline 为 null 时使用）
    public string? CachedText;

    /// <summary>
    /// 从 SourceInline 获取文本内容，或使用缓存的文本（代码块行）
    /// </summary>
    public string GetText()
    {
        if (CachedText != null)
            return CachedText;

        if (SourceInline == null)
            return string.Empty;

        var builder = new StringBuilder();
        ExtractTextFromInline(SourceInline, builder);
        return builder.ToString();
    }

    /// <summary>
    /// 设置文本（用于代码块行等没有 SourceInline 的情况）
    /// </summary>
    public RunInfo SetText(string text)
    {
        var result = this;
        result.CachedText = text;
        return result;
    }

    /// <summary>
    /// 从 SourceInline 获取文本颜色
    /// </summary>
    public Color GetTextColor()
    {
        // 如果 SourceInline 为 null 且有缓存的文本（代码块行），使用深色文字
        if (SourceInline == null && CachedText != null)
            return Color.Black;

        return SourceInline switch
        {
            LinkInline link when !link.IsImage => Color.Blue,
            _ => Color.Black
        };
    }

    /// <summary>
    /// 从 SourceInline 获取背景颜色
    /// </summary>
    public Color? GetBackgroundColor()
    {
        return SourceInline switch
        {
            CodeInline => Color.LightGray,
            _ => null
        };
    }

    private static void ExtractTextFromInline(Inline? inline, StringBuilder builder)
    {
        if (inline == null)
            return;

        switch (inline)
        {
            case LiteralInline literal:
                builder.Append(literal.Content.ToString());
                break;
            case ContainerInline container:
                foreach (var child in container)
                {
                    ExtractTextFromInline(child, builder);
                }

                break;
        }
    }
}

/// <summary>
/// 文本行布局信息 - 统一用于所有文本内容（段落、代码块、表格单元格等）
/// 参考 Typora/Obsidian 的设计：所有文本都转换为行模型
/// </summary>
internal struct LineInfo
{
    // 位置信息
    public float Y;
    public float Height;
    public float StartX;
    public float Width;

    // 文本运行列表（一行内可能有多个不同样式的文本段）
    public List<RunInfo>? Runs;

    // 引用到 Markdig AST（用于获取详细信息和编辑）
    public Block? SourceBlock;
    public Inline? SourceInline;

    // 特殊类型标记（用于绘制时的特殊处理）
    public LineType Type;

    // 表格相关引用（如果来自表格单元格）
    public Table? Table;
    public TableRow? TableRow;
    public TableCell? TableCell;

    /// <summary>
    /// 获取行的完整文本（从 Runs 中提取）
    /// </summary>
    public string GetText()
    {
        if (Runs == null || Runs.Count == 0)
            return string.Empty;

        var builder = new StringBuilder();
        foreach (var run in Runs)
        {
            builder.Append(run.GetText());
        }

        return builder.ToString();
    }

    /// <summary>
    /// 获取行的文本长度
    /// </summary>
    public int GetTextLength()
    {
        if (Runs == null || Runs.Count == 0)
            return 0;

        return Runs.Sum(r => r.GetText().Length);
    }
}

/// <summary>
/// 行类型枚举
/// </summary>
internal enum LineType
{
    Normal, // 普通文本
    Heading, // 标题
    Code, // 行内代码
    CodeBlock, // 代码块行
    Table, // 表格单元格
    Quote, // 引用
    List // 列表项
}

/// <summary>
/// 非文本块的布局信息（图片、分隔线等）
/// 只存储位置和引用，详细信息从 SourceBlock/SourceInline 获取
/// </summary>
internal struct BlockLayoutInfo
{
    public RectangleF Bounds;
    public Block SourceBlock;
    public Inline? SourceInline;
    public BlockLayoutType Type;
}

/// <summary>
/// 非文本块类型
/// </summary>
internal enum BlockLayoutType
{
    Image,
    ThematicBreak,
    HtmlBlock,
    CodeBlock
}

#endregion

#region Layout Manager

/// <summary>
/// 布局管理器：负责计算布局和绘制
/// 设计理念：最小化布局信息，通过引用获取详细信息
/// </summary>
internal class LayoutManager
{
    // 文本行列表（用于选择和绘制）
    private readonly List<LineInfo> _lines = new List<LineInfo>();

    // 非文本块列表（用于绘制）
    private readonly List<BlockLayoutInfo> _blocks = new List<BlockLayoutInfo>();

    // 表格列宽缓存（计算信息，不重复存储）
    private readonly Dictionary<Table, float[]> _tableColumnWidths = new Dictionary<Table, float[]>();

    // 布局缓存
    private MarkdownDocument? _lastLayoutDocument;
    private Size _lastLayoutSize = Size.Empty;
    private Font? _lastLayoutFont;

    public IReadOnlyList<LineInfo> Lines => _lines;
    public IReadOnlyList<BlockLayoutInfo> Blocks => _blocks;

    /// <summary>
    /// 获取表格的列宽（用于绘制边框）
    /// </summary>
    public float[]? GetTableColumnWidths(Table table)
    {
        return _tableColumnWidths.TryGetValue(table, out float[]? widths) ? widths : null;
    }

    /// <summary>
    /// 执行布局计算
    /// </summary>
    public void Layout(MarkdownDocument? document, Graphics g, Font baseFont, Size clientSize,
        int contentPadding, int lineSpacing, int headingSpacing, int quoteIndent,
        int listIndent, int codeBlockPadding)
    {
        if (document == null)
        {
            Clear();
            
            return;
        }

        // 检查布局是否需要更新
        bool fontChanged = _lastLayoutFont == null ||
                           _lastLayoutFont.FontFamily.Name != baseFont.FontFamily.Name ||
                           _lastLayoutFont.Size != baseFont.Size ||
                           _lastLayoutFont.Style != baseFont.Style;

        bool needsLayout = _lastLayoutDocument != document ||
                           _lastLayoutSize != clientSize ||
                           fontChanged;

        if (!needsLayout)
        {
            return; // 布局信息没有变化，跳过布局
        }

        Clear();

        float y = contentPadding;
        float x = contentPadding;

        foreach (var block in document)
        {
            y = LayoutBlock(block, g, baseFont, clientSize, x, y,
                contentPadding, lineSpacing, headingSpacing, quoteIndent, listIndent, codeBlockPadding);
            y += lineSpacing;
        }

        // 更新缓存
        _lastLayoutDocument = document;
        _lastLayoutSize = clientSize;
        _lastLayoutFont = baseFont;
    }

    private void Clear()
    {
        _lines.Clear();
        _blocks.Clear();
        _tableColumnWidths.Clear();
    }

    private float LayoutBlock(Block block, Graphics g, Font baseFont, Size clientSize,
        float x, float y, int contentPadding, int lineSpacing, int headingSpacing,
        int quoteIndent, int listIndent, int codeBlockPadding)
    {
        return block switch
        {
            ParagraphBlock p => LayoutParagraph(p, g, baseFont, x, y, clientSize, contentPadding),
            HeadingBlock h => LayoutHeading(h, g, baseFont, x, y, clientSize, headingSpacing),
            ListBlock l => LayoutList(l, g, baseFont, x, y, listIndent, lineSpacing),
            QuoteBlock q => LayoutQuote(q, g, baseFont, x, y, quoteIndent, clientSize, contentPadding),
            FencedCodeBlock c => LayoutCodeBlock(c, g, baseFont, x, y, clientSize, contentPadding, codeBlockPadding),
            ThematicBreakBlock t => LayoutThematicBreak(t, x, y, clientSize, contentPadding),
            Table table => LayoutTable(table, g, baseFont, x, y, clientSize, contentPadding),
            _ => y
        };
    }

    #region Layout Methods

    private float LayoutParagraph(ParagraphBlock paragraph, Graphics g, Font baseFont,
        float x, float y, Size clientSize, int contentPadding)
    {
        if (paragraph.Inline == null)
            return y;

        float currentY = y;
        int lineHeight = (int)Math.Ceiling(g.MeasureString("A", baseFont).Height);
        float maxWidth = clientSize.Width - contentPadding * 2;
        float lineStartX = x;
        float lineStartY = y;
        List<RunInfo> currentLineRuns = new List<RunInfo>();
        int charIndex = 0;
        int lineIndex = _lines.Count;

        foreach (var inline in paragraph.Inline)
        {
            LayoutInlineWithRuns(inline, g, baseFont, ref x, ref currentY, x, lineHeight, maxWidth,
                ref currentLineRuns, ref lineStartX, ref lineStartY, ref charIndex, ref lineIndex,
                paragraph, null, LineType.Normal);
            // 注意：LayoutInlineWithRuns 内部已经处理了换行和记录行的逻辑，这里不需要重复处理
        }

        if (currentLineRuns.Count > 0)
        {
            RecordLineWithRuns(currentLineRuns, g, lineStartX, lineStartY, lineHeight,
                paragraph, null, LineType.Normal);
        }

        return currentY + lineHeight;
    }

    private float LayoutHeading(HeadingBlock heading, Graphics g, Font baseFont,
        float x, float y, Size clientSize, int headingSpacing)
    {
        float fontSize = baseFont.Size;
        int level = heading.Level;

        fontSize = level switch
        {
            1 => fontSize * 2.0f,
            2 => fontSize * 1.75f,
            3 => fontSize * 1.5f,
            4 => fontSize * 1.25f,
            5 => fontSize * 1.1f,
            _ => fontSize
        };

        using Font headingFont = new Font(baseFont.FontFamily, fontSize, FontStyle.Bold);
        int lineHeight = (int)Math.Ceiling(g.MeasureString("A", headingFont).Height);

        if (heading.Inline == null)
            return y;

        float currentY = y;
        float maxWidth = clientSize.Width - x * 2;
        float lineStartX = x;
        float lineStartY = y;
        List<RunInfo> currentLineRuns = new List<RunInfo>();
        int charIndex = 0;
        int lineIndex = _lines.Count;

        foreach (var inline in heading.Inline)
        {
            LayoutInlineWithRuns(inline, g, headingFont, ref x, ref currentY, x, lineHeight, maxWidth,
                ref currentLineRuns, ref lineStartX, ref lineStartY, ref charIndex, ref lineIndex,
                heading, null, LineType.Heading);
            // 注意：LayoutInlineWithRuns 内部已经处理了换行和记录行的逻辑，这里不需要重复处理
        }

        if (currentLineRuns.Count > 0)
        {
            RecordLineWithRuns(currentLineRuns, g, lineStartX, lineStartY, lineHeight,
                heading, null, LineType.Heading);
        }

        return currentY + lineHeight + headingSpacing;
    }

    private float LayoutList(ListBlock list, Graphics g, Font baseFont,
        float x, float y, int listIndent, int lineSpacing)
    {
        float currentY = y;
        int lineHeight = (int)Math.Ceiling(g.MeasureString("A", baseFont).Height);
        int itemNumber = 1;

        foreach (var item in list)
        {
            if (item is ListItemBlock listItem)
            {
                string bullet = list.IsOrdered ? $"{itemNumber}. " : "• ";
                float itemX = x + g.MeasureString(bullet, baseFont).Width;

                foreach (var block in listItem)
                {
                    if (block is ParagraphBlock paragraph)
                    {
                        currentY = LayoutParagraph(paragraph, g, baseFont, itemX, currentY,
                            new Size((int)(itemX + 1000), 1000), 0);
                    }
                }

                currentY += lineSpacing;
                if (list.IsOrdered)
                    itemNumber++;
            }
        }

        return currentY;
    }

    private float LayoutQuote(QuoteBlock quote, Graphics g, Font baseFont,
        float x, float y, int quoteIndent, Size clientSize, int contentPadding)
    {
        float currentY = y;
        float quoteX = x + quoteIndent;

        foreach (var block in quote)
        {
            if (block is ParagraphBlock paragraph)
            {
                currentY = LayoutParagraph(paragraph, g, baseFont, quoteX, currentY,
                    clientSize, contentPadding);
            }
        }

        return currentY;
    }

    private float LayoutCodeBlock(FencedCodeBlock codeBlock, Graphics g, Font baseFont,
        float x, float y, Size clientSize, int contentPadding, int codeBlockPadding)
    {
        var codeBuilder = new StringBuilder();
        foreach (var line in codeBlock.Lines.Lines)
        {
            if (line.Slice.Text != null)
            {
                codeBuilder.AppendLine(line.Slice.ToString());
            }
        }

        string code = codeBuilder.ToString().TrimEnd('\r', '\n');

        if (string.IsNullOrEmpty(code))
            return y;

        Font codeFont = new Font("Consolas", baseFont.Size, FontStyle.Regular);
        int lineHeight = (int)Math.Ceiling(g.MeasureString("A", codeFont).Height);
        int maxWidth = clientSize.Width - contentPadding * 2 - codeBlockPadding * 2;

        string[] codeLines = code.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        float codeBlockHeight = codeLines.Length * lineHeight + codeBlockPadding * 2;
        float codeBlockWidth = clientSize.Width - contentPadding * 2;

        // 记录代码块背景信息（只记录一次）
        _blocks.Add(new BlockLayoutInfo
        {
            Bounds = new RectangleF(x, y, codeBlockWidth, codeBlockHeight),
            SourceBlock = codeBlock,
            Type = BlockLayoutType.CodeBlock
        });

        float currentY = y + codeBlockPadding;

        foreach (var lineText in codeLines)
        {
            // 代码块行：创建单个 Run，SourceInline 为 null（代码块行不是 Inline）
            var run = new RunInfo
            {
                StartX = 0,
                Width = g.MeasureString(lineText, codeFont).Width,
                FontFamily = codeFont.FontFamily.Name,
                FontSize = codeFont.Size,
                FontStyle = codeFont.Style,
                SourceInline = null, // 代码块行没有对应的 Inline
                StartCharIndex = 0,
                EndCharIndex = lineText.Length
            };
            run = run.SetText(lineText); // 设置缓存的文本（注意：SetText 返回新的 RunInfo）

            var lineInfo = new LineInfo
            {
                Y = currentY,
                Height = lineHeight,
                StartX = x + codeBlockPadding,
                Width = run.Width,
                Runs = new List<RunInfo> { run },
                SourceBlock = codeBlock,
                Type = LineType.CodeBlock
            };

            _lines.Add(lineInfo);
            currentY += lineHeight;
        }

        codeFont.Dispose();
        return y + codeBlockHeight;
    }

    private float LayoutThematicBreak(ThematicBreakBlock thematicBreak, float x, float y,
        Size clientSize, int contentPadding)
    {
        _blocks.Add(new BlockLayoutInfo
        {
            Bounds = new RectangleF(contentPadding, y + 5, clientSize.Width - contentPadding * 2, 2),
            SourceBlock = thematicBreak,
            Type = BlockLayoutType.ThematicBreak
        });

        return y + 15;
    }

    private float LayoutTable(Table table, Graphics g, Font baseFont,
        float x, float y, Size clientSize, int contentPadding)
    {
        if (table.Count == 0)
            return y;

        // 获取列数
        int columnCount = 0;
        if (table[0] is TableRow firstRow)
        {
            columnCount = firstRow.Count;
        }

        if (columnCount == 0)
            return y;

        // 计算列宽（缓存计算结果）
        if (!_tableColumnWidths.TryGetValue(table, out float[]? columnWidths))
        {
            columnWidths = CalculateTableColumnWidths(table, g, baseFont, clientSize, contentPadding);
            _tableColumnWidths[table] = columnWidths;
        }

        float cellPadding = 8;
        float borderWidth = 1;
        float currentY = y + borderWidth;
        int rowIndex = 0;

        foreach (var row in table)
        {
            if (row is TableRow tableRow)
            {
                bool isHeader = rowIndex == 0;
                float maxRowHeight = 0;
                float currentX = x + borderWidth;
                int lineHeight = (int)Math.Ceiling(g.MeasureString("A", baseFont).Height);

                for (int col = 0; col < Math.Min(tableRow.Count, columnCount); col++)
                {
                    if (tableRow[col] is TableCell cell)
                    {
                        string cellText = GetCellText(cell);
                        float cellWidth = columnWidths[col];
                        SizeF textSize = g.MeasureString(cellText, baseFont,
                            new SizeF((int)(cellWidth - cellPadding * 2), int.MaxValue));
                        float cellHeight = Math.Max(textSize.Height + cellPadding * 2, lineHeight);

                        // 将单元格文本转换为行（表格单元格也是文本）
                        int lineIdx = _lines.Count;
                        RecordLine(cellText, baseFont, g, currentX + cellPadding, currentY + cellPadding,
                            (int)textSize.Height, cell, null, LineType.Table);

                        // 设置表格引用
                        if (lineIdx < _lines.Count)
                        {
                            var lineInfo = _lines[lineIdx];
                            lineInfo.Table = table;
                            lineInfo.TableRow = tableRow;
                            lineInfo.TableCell = cell;
                            _lines[lineIdx] = lineInfo;
                        }

                        maxRowHeight = Math.Max(maxRowHeight, cellHeight);
                        currentX += columnWidths[col] + borderWidth;
                    }
                }

                currentY += maxRowHeight + borderWidth;
                rowIndex++;
            }
        }

        return currentY;
    }

    private float[] CalculateTableColumnWidths(Table table, Graphics g, Font baseFont,
        Size clientSize, int contentPadding)
    {
        int columnCount = 0;
        if (table[0] is TableRow firstRow)
        {
            columnCount = firstRow.Count;
        }

        if (columnCount == 0)
            return Array.Empty<float>();

        float[] columnWidths = new float[columnCount];
        float totalAvailableWidth = clientSize.Width - contentPadding * 2;
        float cellPadding = 8;
        float borderWidth = 1;
        float totalMinWidth = borderWidth * (columnCount + 1);

        // 计算每列的最小宽度
        foreach (var row in table)
        {
            if (row is TableRow tableRow)
            {
                for (int col = 0; col < Math.Min(tableRow.Count, columnCount); col++)
                {
                    if (tableRow[col] is TableCell cell)
                    {
                        string cellText = GetCellText(cell);
                        float minWidth = g.MeasureString(cellText, baseFont).Width + cellPadding * 2;
                        if (columnWidths[col] < minWidth)
                        {
                            columnWidths[col] = minWidth;
                        }
                    }
                }
            }
        }

        foreach (var width in columnWidths)
        {
            totalMinWidth += width;
        }

        // 如果总宽度超过可用宽度，按比例缩放
        if (totalMinWidth > totalAvailableWidth)
        {
            float scale = totalAvailableWidth / totalMinWidth;
            for (int i = 0; i < columnCount; i++)
            {
                columnWidths[i] *= scale;
            }
        }

        return columnWidths;
    }

    private void LayoutInline(Inline inline, Graphics g, Font currentFont, ref float x, ref float y,
        float startX, int lineHeight, float maxWidth, ref StringBuilder currentLineText,
        ref Font? currentLineFont, ref float lineStartX, ref float lineStartY, ref int charIndex, ref int lineIndex,
        Block? sourceBlock, Inline? sourceInline, LineType lineType, Color textColor, Color? backgroundColor)
    {
        switch (inline)
        {
            case LiteralInline literal:
                string text = literal.Content.ToString();
                SizeF textSize = g.MeasureString(text, currentFont);

                // 如果字体改变，先记录之前的文本
                if (currentLineFont != null && currentLineFont != currentFont && currentLineText.Length > 0)
                {
                    RecordLine(currentLineText.ToString(), currentLineFont, g, lineStartX, lineStartY, lineHeight,
                        sourceBlock, sourceInline, lineType);
                    lineStartX = x;
                    currentLineText.Clear();
                }

                if (x + textSize.Width > startX + maxWidth && x > startX)
                {
                    if (currentLineText.Length > 0)
                    {
                        RecordLine(currentLineText.ToString(), currentFont, g, lineStartX, lineStartY, lineHeight,
                            sourceBlock, sourceInline, lineType);
                        currentLineText.Clear();
                    }

                    x = startX;
                    y += lineHeight;
                    lineStartY = y;
                    lineStartX = startX;
                    lineIndex++;
                    currentLineFont = null;
                }

                // 更新当前行的字体
                if (currentLineFont == null)
                {
                    currentLineFont = currentFont;
                }

                currentLineText.Append(text);
                x += textSize.Width;
                charIndex += text.Length;
                break;

            case EmphasisInline emphasis:
                FontStyle style = emphasis.DelimiterCount == 2 ? FontStyle.Bold : FontStyle.Italic;
                using (Font emphasisFont = new Font(currentFont.FontFamily, currentFont.Size,
                           currentFont.Style | style)) // 合并样式
                {
                    foreach (var subInline in emphasis)
                    {
                        LayoutInline(subInline, g, emphasisFont, ref x, ref y, startX, lineHeight, maxWidth,
                            ref currentLineText, ref currentLineFont, ref lineStartX, ref lineStartY, ref charIndex,
                            ref lineIndex,
                            sourceBlock, emphasis, lineType, textColor, backgroundColor);
                    }
                }

                break;

            case LinkInline link when !link.IsImage:
                using (Font linkFont = new Font(currentFont, FontStyle.Underline))
                {
                    foreach (var subInline in link)
                    {
                        LayoutInline(subInline, g, linkFont, ref x, ref y, startX, lineHeight, maxWidth,
                            ref currentLineText, ref currentLineFont, ref lineStartX, ref lineStartY, ref charIndex,
                            ref lineIndex,
                            sourceBlock, link, lineType, Color.Blue, backgroundColor);
                    }
                }

                break;

            case LinkInline link when link.IsImage:
                // 图片作为非文本块处理
                if (sourceBlock != null)
                {
                    _blocks.Add(new BlockLayoutInfo
                    {
                        Bounds = new RectangleF(x, y, 100, 100), // 占位，实际应从图片加载
                        SourceBlock = sourceBlock,
                        SourceInline = link,
                        Type = BlockLayoutType.Image
                    });
                }

                break;

            case CodeInline code:
                using (Font codeFont = new Font("Consolas", currentFont.Size, FontStyle.Regular))
                {
                    string codeText = code.Content.ToString();
                    SizeF codeSize = g.MeasureString(codeText, codeFont);

                    // 如果字体改变，先记录之前的文本
                    if (currentLineFont != null && currentLineFont != codeFont && currentLineText.Length > 0)
                    {
                        RecordLine(currentLineText.ToString(), currentLineFont, g, lineStartX, lineStartY, lineHeight,
                            sourceBlock, sourceInline, lineType);
                        lineStartX = x;
                        currentLineText.Clear();
                    }

                    if (x + codeSize.Width > startX + maxWidth && x > startX)
                    {
                        if (currentLineText.Length > 0)
                        {
                            RecordLine(currentLineText.ToString(), codeFont, g, lineStartX, lineStartY, lineHeight,
                                sourceBlock, sourceInline, lineType);
                            currentLineText.Clear();
                        }

                        x = startX;
                        y += lineHeight;
                        lineStartY = y;
                        lineStartX = startX;
                        lineIndex++;
                        currentLineFont = null;
                    }

                    currentLineFont = codeFont;
                    currentLineText.Append(codeText);
                    x += codeSize.Width;
                    charIndex += codeText.Length;
                }

                break;
        }
    }

    private void LayoutInlineWithRuns(Inline inline, Graphics g, Font currentFont, ref float x, ref float y,
        float startX, int lineHeight, float maxWidth, ref List<RunInfo> currentLineRuns,
        ref float lineStartX, ref float lineStartY, ref int charIndex, ref int lineIndex,
        Block? sourceBlock, Inline? sourceInline, LineType lineType)
    {
        switch (inline)
        {
            case LiteralInline literal:
                string text = literal.Content.ToString();

                // 如果文本为空，跳过
                if (string.IsNullOrEmpty(text))
                    break;

                // 处理文本，可能需要分割成多行
                float availableWidth = startX + maxWidth - x;
                string remainingText = text;

                while (!string.IsNullOrEmpty(remainingText))
                {
                    // 测量当前可用宽度能容纳多少文本
                    SizeF textSize = g.MeasureString(remainingText, currentFont);

                    // 如果文本超出当前行，需要分割
                    if (x + textSize.Width > startX + maxWidth && x > startX && availableWidth > 0)
                    {
                        // 找到能放入当前行的文本长度
                        int charsThatFit = 0;
                        float currentWidth = 0;
                        for (int i = 0; i < remainingText.Length; i++)
                        {
                            string testText = remainingText.Substring(0, i + 1);
                            SizeF testSize = g.MeasureString(testText, currentFont);
                            if (x + testSize.Width <= startX + maxWidth)
                            {
                                charsThatFit = i + 1;
                                currentWidth = testSize.Width;
                            }
                            else
                            {
                                break;
                            }
                        }

                        // 如果找不到合适的分割点（比如单个字符就超出），至少放一个字符
                        if (charsThatFit == 0)
                            charsThatFit = 1;

                        // 记录当前行的 Runs（如果有）
                        if (currentLineRuns.Count > 0)
                        {
                            RecordLineWithRuns(currentLineRuns, g, lineStartX, lineStartY, lineHeight,
                                sourceBlock, sourceInline, lineType);
                            currentLineRuns.Clear();
                        }

                        // 移动到下一行
                        x = startX;
                        y += lineHeight;
                        lineStartY = y;
                        lineStartX = startX;
                        lineIndex++;

                        // 添加新行的文本片段
                        string lineText = remainingText.Substring(0, charsThatFit);
                        SizeF lineTextSize = g.MeasureString(lineText, currentFont);
                        int runStartChar = charIndex;

                        // 创建新行的 Run
                        var newRun = new RunInfo
                        {
                            StartX = 0, // 新行的起始位置
                            Width = lineTextSize.Width,
                            FontFamily = currentFont.FontFamily.Name,
                            FontSize = currentFont.Size,
                            FontStyle = currentFont.Style,
                            SourceInline = sourceInline ?? literal,
                            StartCharIndex = runStartChar,
                            EndCharIndex = runStartChar + lineText.Length
                        };

                        // 如果还有剩余文本需要继续处理，这一行应该立即记录（因为后续文本会换到更下面的行）
                        // 否则，将 Run 添加到 currentLineRuns，等待后续元素或最后由 LayoutParagraph 记录
                        if (remainingText.Length > charsThatFit)
                        {
                            // 还有剩余文本，这一行应该立即记录
                            currentLineRuns.Add(newRun);
                            RecordLineWithRuns(currentLineRuns, g, lineStartX, lineStartY, lineHeight,
                                sourceBlock, sourceInline, lineType);
                            currentLineRuns.Clear();
                        }
                        else
                        {
                            // 没有剩余文本，将 Run 添加到 currentLineRuns
                            currentLineRuns.Add(newRun);
                        }

                        // 更新 x 位置
                        x = startX + lineTextSize.Width;
                        charIndex += lineText.Length;

                        // 继续处理剩余文本
                        remainingText = remainingText.Substring(charsThatFit);
                        availableWidth = maxWidth;
                    }
                    else
                    {
                        // 文本可以放入当前行
                        int runStartChar = charIndex;
                        currentLineRuns.Add(new RunInfo
                        {
                            StartX = x - lineStartX,
                            Width = textSize.Width,
                            FontFamily = currentFont.FontFamily.Name,
                            FontSize = currentFont.Size,
                            FontStyle = currentFont.Style,
                            SourceInline = sourceInline ?? literal,
                            StartCharIndex = runStartChar,
                            EndCharIndex = runStartChar + remainingText.Length
                        });

                        x += textSize.Width;
                        charIndex += remainingText.Length;
                        remainingText = string.Empty; // 处理完成
                    }
                }

                break;

            case EmphasisInline emphasis:
                FontStyle style = emphasis.DelimiterCount == 2 ? FontStyle.Bold : FontStyle.Italic;
                using (Font emphasisFont =
                       new Font(currentFont.FontFamily, currentFont.Size, currentFont.Style | style))
                {
                    foreach (var subInline in emphasis)
                    {
                        LayoutInlineWithRuns(subInline, g, emphasisFont, ref x, ref y, startX, lineHeight, maxWidth,
                            ref currentLineRuns, ref lineStartX, ref lineStartY, ref charIndex, ref lineIndex,
                            sourceBlock, emphasis, lineType);
                    }
                }

                break;

            case LinkInline link when !link.IsImage:
                using (Font linkFont = new Font(currentFont, FontStyle.Underline))
                {
                    foreach (var subInline in link)
                    {
                        LayoutInlineWithRuns(subInline, g, linkFont, ref x, ref y, startX, lineHeight, maxWidth,
                            ref currentLineRuns, ref lineStartX, ref lineStartY, ref charIndex, ref lineIndex,
                            sourceBlock, link, lineType);
                    }
                }

                break;

            case CodeInline code:
                using (Font codeFont = new Font("Consolas", currentFont.Size, FontStyle.Regular))
                {
                    string codeText = code.Content.ToString();
                    SizeF codeSize = g.MeasureString(codeText, codeFont);

                    if (x + codeSize.Width > startX + maxWidth && x > startX)
                    {
                        if (currentLineRuns.Count > 0)
                        {
                            RecordLineWithRuns(currentLineRuns, g, lineStartX, lineStartY, lineHeight,
                                sourceBlock, sourceInline, lineType);
                            currentLineRuns.Clear();
                        }

                        x = startX;
                        y += lineHeight;
                        lineStartY = y;
                        lineStartX = startX;
                        lineIndex++;
                    }

                    int codeRunStartChar = charIndex;
                    currentLineRuns.Add(new RunInfo
                    {
                        StartX = x - lineStartX,
                        Width = codeSize.Width,
                        FontFamily = codeFont.FontFamily.Name,
                        FontSize = codeFont.Size,
                        FontStyle = codeFont.Style,
                        SourceInline = code, // CodeInline 可以直接获取文本和颜色
                        StartCharIndex = codeRunStartChar,
                        EndCharIndex = codeRunStartChar + codeText.Length
                    });

                    x += codeSize.Width;
                    charIndex += codeText.Length;
                }

                break;
        }
    }

    private void RecordLineWithRuns(List<RunInfo> runs, Graphics g, float startX, float startY, int lineHeight,
        Block? sourceBlock, Inline? sourceInline, LineType lineType)
    {
        if (runs.Count == 0)
            return;

        // 计算总宽度
        float totalWidth = runs.Sum(r => r.Width);

        // 创建 LineInfo
        var lineInfo = new LineInfo
        {
            Y = startY,
            Height = lineHeight,
            StartX = startX,
            Width = totalWidth,
            Runs = new List<RunInfo>(runs),
            SourceBlock = sourceBlock,
            SourceInline = sourceInline,
            Type = lineType
        };

        _lines.Add(lineInfo);
    }

    private int GetTotalTextLength(List<RunInfo> runs)
    {
        return runs.Sum(r => r.GetText().Length);
    }

    private LineInfo RecordLine(string text, Font font, Graphics g, float startX, float startY, int lineHeight,
        Block? sourceBlock, Inline? sourceInline, LineType lineType)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new LineInfo();
        }

        SizeF textSize = g.MeasureString(text, font);

        // 创建单个 Run（文本和颜色从 sourceInline 获取）
        var run = new RunInfo
        {
            StartX = 0,
            Width = textSize.Width,
            FontFamily = font.FontFamily.Name,
            FontSize = font.Size,
            FontStyle = font.Style,
            SourceInline = sourceInline, // 如果为 null，需要通过 SetText 设置文本
            StartCharIndex = 0,
            EndCharIndex = text.Length
        };

        // 如果 SourceInline 为 null（如表格单元格、代码块行），需要设置缓存的文本
        if (sourceInline == null)
        {
            run = run.SetText(text);
        }

        var lineInfo = new LineInfo
        {
            Y = startY,
            Height = lineHeight,
            StartX = startX,
            Width = textSize.Width,
            Runs = new List<RunInfo> { run },
            SourceBlock = sourceBlock,
            SourceInline = sourceInline,
            Type = lineType
        };

        _lines.Add(lineInfo);
        return lineInfo;
    }

    private string GetCellText(TableCell cell)
    {
        var textBuilder = new StringBuilder();
        foreach (var block in cell)
        {
            if (block is ParagraphBlock paragraph && paragraph.Inline != null)
            {
                foreach (var inline in paragraph.Inline)
                {
                    ExtractTextFromInline(inline, textBuilder);
                }
            }
        }

        return textBuilder.ToString();
    }

    private void ExtractTextFromInline(Inline? inline, StringBuilder builder)
    {
        if (inline == null)
            return;

        switch (inline)
        {
            case LiteralInline literal:
                builder.Append(literal.Content.ToString());
                break;
            case ContainerInline container:
                foreach (var child in container)
                {
                    ExtractTextFromInline(child, builder);
                }

                break;
        }
    }

    #endregion

    #region Paint Methods

    /// <summary>
    /// 绘制所有内容
    /// </summary>
    public void Paint(Graphics g, int scrollY, Size clientSize, int contentPadding, int codeBlockPadding)
    {
        // 先绘制非文本块（背景、图片等），确保背景在文字下方
        foreach (var block in _blocks)
        {
            float y = block.Bounds.Y - scrollY;
            if (y + block.Bounds.Height < 0 || y > clientSize.Height)
                continue;

            PaintBlock(block, g, y, clientSize, contentPadding);
        }

        // 然后绘制文本行（文字在背景上方）
        foreach (var line in _lines)
        {
            float y = line.Y - scrollY;

            // 只绘制可见的行
            if (y + line.Height < 0 || y > clientSize.Height)
                continue;

            PaintLine(line, g, y, codeBlockPadding);
        }
    }

    private void PaintLine(LineInfo line, Graphics g, float y, int codeBlockPadding)
    {
        // 代码块背景在 PaintBlock 中统一绘制，这里跳过
        // 表格单元格背景在 PaintTable 中统一绘制

        // 如果有 Runs，按 Run 绘制（支持一行内多种样式）
        if (line.Runs != null && line.Runs.Count > 0)
        {
            foreach (var run in line.Runs)
            {
                using Font runFont = new Font(run.FontFamily, run.FontSize, run.FontStyle);

                // 绘制 Run 背景（从 SourceInline 获取）
                // 注意：代码块行的背景在 PaintBlock 中统一绘制，这里不绘制
                Color? bgColor = run.GetBackgroundColor();
                if (bgColor.HasValue && line.Type != LineType.CodeBlock)
                {
                    using Brush bgBrush = new SolidBrush(bgColor.Value);
                    g.FillRectangle(bgBrush, line.StartX + run.StartX, y, run.Width, line.Height);
                }

                // 绘制 Run 文本（从 SourceInline 获取）
                string runText = run.GetText();
                if (!string.IsNullOrEmpty(runText))
                {
                    // 代码块行使用深色文字，确保在浅灰色背景上可见
                    Color textColor = line.Type == LineType.CodeBlock ? Color.Black : run.GetTextColor();
                    using Brush textBrush = new SolidBrush(textColor);
                    g.DrawString(runText, runFont, textBrush, line.StartX + run.StartX, y);
                }
            }
        }
        // 如果没有 Runs，不绘制（这种情况不应该发生）
    }

    private void PaintBlock(BlockLayoutInfo block, Graphics g, float y, Size clientSize, int contentPadding)
    {
        switch (block.Type)
        {
            case BlockLayoutType.ThematicBreak:
            {
                using Pen pen = new Pen(Color.Gray, 2);
                g.DrawLine(pen, contentPadding, y, clientSize.Width - contentPadding, y);
            }
                break;

            case BlockLayoutType.CodeBlock:
            {
                // 绘制代码块背景和边框
                RectangleF bgRect = new RectangleF(block.Bounds.X, y, block.Bounds.Width, block.Bounds.Height);
                using Brush bgBrush = new SolidBrush(Color.LightGray);
                g.FillRectangle(bgBrush, bgRect);
                g.DrawRectangle(Pens.Gray, Rectangle.Round(bgRect));
            }
                break;

            case BlockLayoutType.Image:
            {
                // 图片绘制逻辑（可以从 SourceInline 获取详细信息）
                if (block.SourceInline is LinkInline link && link.IsImage)
                {
                    // 绘制占位符或实际图片
                    g.DrawRectangle(Pens.Gray, Rectangle.Round(block.Bounds));
                    if (!string.IsNullOrEmpty(link.Url))
                    {
                        using Font font = new Font("Arial", 8);
                        g.DrawString($"[Image: {link.Url}]", font, Brushes.Gray, block.Bounds);
                    }
                }
            }
                break;
        }
    }

    #endregion
}

#endregion

public class MarkdownViewer : ScrollableControl
{
    private MarkdownDocument? _markdownDocument;
    private readonly LayoutManager _layoutManager = new LayoutManager();

    // 选择支持
    private struct SelectionPoint
    {
        public int LineIndex;
        public int CharIndex;
        public float X;
        public float Y;
    }

    private SelectionPoint? _selectionStartPoint;
    private SelectionPoint? _selectionEndPoint;
    private Point _selectionStart = Point.Empty;
    private Point _selectionEnd = Point.Empty;
    private bool _isSelecting = false;
    private string _selectedText = string.Empty;

    // 常量
    private const int ContentPadding = 10;
    private const int LineSpacing = 5;
    private const int HeadingSpacing = 15;
    private const int QuoteIndent = 20;
    private const int ListIndent = 20;
    private const int CodeBlockPadding = 8;

    internal MarkdownDocument? markdownDocument
    {
        get => _markdownDocument;
        set
        {
            _markdownDocument = value;
            this.Invalidate();
        }
    }

    internal String markdownText;

    public String MarkdownText
    {
        get => markdownText;
        set
        {
            markdownText = value;
            _markdownDocument = null;
            Invalidate();
        }
    }

    public MarkdownViewer()
    {
        this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                      ControlStyles.DoubleBuffer | ControlStyles.ResizeRedraw, true);
        this.AutoScroll = true;
        this.Cursor = Cursors.IBeam;
        this.BackColor = Color.White;

        // 启用鼠标事件
        this.MouseDown += MDViewer_MouseDown;
        this.MouseMove += MDViewer_MouseMove;
        this.MouseUp += MDViewer_MouseUp;
        this.KeyDown += MDViewer_KeyDown;

        // 处理滚动事件
        this.Scroll += MDViewer_Scroll;

        // 处理大小改变事件
        this.Resize += MDViewer_Resize;
    }

    private void MDViewer_Scroll(object? sender, ScrollEventArgs e)
    {
        this.Invalidate();
    }

    private void MDViewer_Resize(object? sender, EventArgs e)
    {
        this.Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        this.Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (string.IsNullOrEmpty(markdownText))
        {
            return base.GetPreferredSize(proposedSize);
        }

        MarkdownDocument? doc = _markdownDocument;
        if (doc == null)
        {
            var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
            doc = Markdown.Parse(markdownText, pipeline);
        }

        int width = proposedSize.Width > 0
            ? proposedSize.Width
            : (ClientSize.Width > 0 ? ClientSize.Width : 100);
        if (width <= 0)
            width = 100;

        Size clientSize = new Size(width, proposedSize.Height > 0 ? proposedSize.Height : 1000);

        var tempLayoutManager = new LayoutManager();

        // 测量时控件可能尚未创建句柄，CreateGraphics() 会失败；使用屏幕 DC 即可。
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
        {
            Font fontToUse = Font ?? SystemFonts.DefaultFont;
            tempLayoutManager.Layout(doc, g, fontToUse, clientSize,
                ContentPadding, LineSpacing, HeadingSpacing, QuoteIndent, ListIndent, CodeBlockPadding);

            float maxY = 0;
            float maxWidth = 0;

            foreach (var line in tempLayoutManager.Lines)
            {
                maxY = Math.Max(maxY, line.Y + line.Height);
                maxWidth = Math.Max(maxWidth, line.StartX + line.Width);
            }

            foreach (var block in tempLayoutManager.Blocks)
            {
                maxY = Math.Max(maxY, block.Bounds.Bottom);
                maxWidth = Math.Max(maxWidth, block.Bounds.Right);
            }

            int preferredHeight = (int)Math.Ceiling(maxY) + ContentPadding * 2;
            int preferredWidth = (int)Math.Ceiling(maxWidth) + ContentPadding * 2;

            // proposedSize.Width is only a *layout* constraint (wrapping width), not a minimum
            // display width. Do not inflate preferred width to proposed — that breaks spreadsheet
            // AutoFitColumn (e.g. 8192px proposed → column becomes thousands of pixels wide).

            return new Size(preferredWidth, preferredHeight);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (_markdownDocument == null)
        {
            var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
            _markdownDocument = Markdown.Parse(markdownText, pipeline);
        }

        Graphics g = e.Graphics;
        g.Clear(this.BackColor);

        // 执行布局
        _layoutManager.Layout(_markdownDocument, g, this.Font, this.ClientSize,
            ContentPadding, LineSpacing, HeadingSpacing, QuoteIndent, ListIndent, CodeBlockPadding);

        // 绘制内容
        int scrollY = -this.AutoScrollPosition.Y;
        _layoutManager.Paint(g, scrollY, this.ClientSize, ContentPadding, CodeBlockPadding);

        // 绘制表格边框（需要单独处理）
        PaintTableBorders(g, scrollY);

        // 绘制选择高亮
        if (_isSelecting || (_selectionStartPoint.HasValue && _selectionEndPoint.HasValue))
        {
            DrawSelection(g, scrollY);
        }

        // 更新滚动区域
        UpdateScrollArea();
    }

    private void PaintTableBorders(Graphics g, int scrollY)
    {
        // 从 LineInfo 中提取表格信息并绘制边框
        var tableGroups = _layoutManager.Lines
            .Where(l => l.Type == LineType.Table && l.Table != null)
            .GroupBy(l => l.Table);

        using Pen borderPen = new Pen(Color.Gray, 1);

        foreach (var tableGroup in tableGroups)
        {
            var table = tableGroup.Key!;
            var lines = tableGroup.ToList();

            if (lines.Count == 0)
                continue;

            // 获取列宽
            float[]? columnWidths = _layoutManager.GetTableColumnWidths(table);
            if (columnWidths == null || columnWidths.Length == 0)
                continue;

            // 按行分组
            var rowGroups = lines.GroupBy(l => l.TableRow).ToList();
            if (rowGroups.Count == 0)
                continue;

            float cellPadding = 8;
            float borderWidth = 1;
            float tableStartX = lines.Min(l => l.StartX) - cellPadding;
            float tableStartY = lines.Min(l => l.Y) - scrollY - cellPadding;

            // 计算表格的总宽度和总高度
            float tableWidth = columnWidths.Sum() + borderWidth * (columnWidths.Length + 1);
            float currentY = tableStartY;
            float totalHeight = 0;

            // 计算每行的高度
            foreach (var rowGroup in rowGroups)
            {
                float rowHeight = rowGroup.Max(l => l.Height) + cellPadding * 2;
                totalHeight += rowHeight + borderWidth;
            }

            totalHeight += borderWidth; // 底部边框

            // 绘制外边框
            g.DrawRectangle(borderPen, tableStartX, tableStartY, tableWidth, totalHeight);

            // 绘制列之间的垂直线
            float currentX = tableStartX + borderWidth;
            for (int col = 0; col < columnWidths.Length - 1; col++)
            {
                currentX += columnWidths[col] + borderWidth;
                g.DrawLine(borderPen, currentX, tableStartY, currentX, tableStartY + totalHeight);
            }

            // 绘制行之间的水平线
            currentY = tableStartY + borderWidth;
            foreach (var rowGroup in rowGroups)
            {
                float rowHeight = rowGroup.Max(l => l.Height) + cellPadding * 2;
                currentY += rowHeight + borderWidth;
                g.DrawLine(borderPen, tableStartX, currentY, tableStartX + tableWidth, currentY);
            }
        }
    }

    private void UpdateScrollArea()
    {
        float maxY = 0;
        foreach (var line in _layoutManager.Lines)
        {
            maxY = Math.Max(maxY, line.Y + line.Height);
        }

        foreach (var block in _layoutManager.Blocks)
        {
            maxY = Math.Max(maxY, block.Bounds.Bottom);
        }

        int totalHeight = (int)maxY + ContentPadding * 2;
        Size newSize = new Size(this.ClientSize.Width, totalHeight);

        if (this.AutoScrollMinSize != newSize)
        {
            this.AutoScrollMinSize = newSize;
        }
    }

    private void DrawSelection(Graphics g, int scrollY)
    {
        if (!_selectionStartPoint.HasValue || !_selectionEndPoint.HasValue)
            return;

        var start = _selectionStartPoint.Value;
        var end = _selectionEndPoint.Value;

        // 规范化选择点
        if (start.LineIndex > end.LineIndex ||
            (start.LineIndex == end.LineIndex && start.CharIndex > end.CharIndex))
        {
            var temp = start;
            start = end;
            end = temp;
        }

        var lines = _layoutManager.Lines;
        if (lines.Count == 0)
            return;

        using Brush selectionBrush = new SolidBrush(Color.FromArgb(100, SystemColors.Highlight));
        using Bitmap bmp = new Bitmap(1, 1);
        using Graphics measureG = Graphics.FromImage(bmp);

        // 遍历选择范围内的所有行
        for (int lineIdx = start.LineIndex; lineIdx <= end.LineIndex && lineIdx < lines.Count; lineIdx++)
        {
            var line = lines[lineIdx];
            float y = line.Y - scrollY;
            float height = line.Height;

            string lineText = line.GetText();
            int startChar = 0;
            int endChar = lineText.Length;

            // 确定这一行的选择范围
            if (lineIdx == start.LineIndex)
                startChar = start.CharIndex;
            if (lineIdx == end.LineIndex)
                endChar = end.CharIndex;

            if (startChar < endChar && startChar < lineText.Length)
            {
                float x = line.StartX;
                float width = 0;

                // 如果选择的是整行
                if (startChar == 0 && endChar == lineText.Length)
                {
                    width = line.Width;
                }
                else if (line.Runs != null && line.Runs.Count > 0)
                {
                    // 使用 Runs 计算精确位置
                    float currentX = line.StartX;
                    int currentCharIndex = 0;

                    foreach (var run in line.Runs)
                    {
                        string runText = run.GetText();
                        int runStart = currentCharIndex;
                        int runEnd = currentCharIndex + runText.Length;

                        // 计算这个 Run 中选中的部分
                        if (runEnd > startChar && runStart < endChar)
                        {
                            int runStartChar = Math.Max(startChar - runStart, 0);
                            int runEndChar = Math.Min(endChar - runStart, runText.Length);

                            if (runStartChar < runEndChar)
                            {
                                using Font runFont = new Font(run.FontFamily, run.FontSize, run.FontStyle);
                                string beforeText = runText.Substring(0, runStartChar);
                                string selectedText = runText.Substring(runStartChar, runEndChar - runStartChar);

                                float runX = currentX;
                                if (runStartChar > 0)
                                {
                                    runX += measureG.MeasureString(beforeText, runFont).Width;
                                }

                                float runWidth = measureG.MeasureString(selectedText, runFont).Width;

                                // 如果是第一个 Run，设置起始位置
                                if (runStart == currentCharIndex && runStartChar == 0)
                                {
                                    x = runX;
                                }

                                // 绘制这个 Run 的选中部分
                                RectangleF highlightRect = new RectangleF(runX, y, runWidth, height);
                                g.FillRectangle(selectionBrush, highlightRect);
                            }
                        }

                        currentX += run.Width;
                        currentCharIndex += run.GetText().Length;
                    }

                    // 计算总宽度
                    width = currentX - x;
                }
                else
                {
                    // 向后兼容：没有 Runs 的情况（使用第一个 Run 的字体）
                    if (line.Runs != null && line.Runs.Count > 0)
                    {
                        var firstRun = line.Runs[0];
                        using Font font = new Font(firstRun.FontFamily, firstRun.FontSize, firstRun.FontStyle);
                        string beforeText = lineText.Substring(0, startChar);
                        string selectedText = lineText.Substring(startChar,
                            Math.Min(endChar - startChar, lineText.Length - startChar));

                        if (startChar > 0)
                        {
                            x += measureG.MeasureString(beforeText, font).Width;
                        }

                        width = measureG.MeasureString(selectedText, font).Width;
                        RectangleF highlightRect = new RectangleF(x, y, width, height);
                        g.FillRectangle(selectionBrush, highlightRect);
                    }
                }
            }
        }
    }

    private SelectionPoint? FindSelectionPoint(Point mousePos)
    {
        var lines = _layoutManager.Lines;
        if (lines.Count == 0)
            return null;

        int scrollY = -this.AutoScrollPosition.Y;
        Point docPos = new Point(mousePos.X, mousePos.Y + scrollY);

        // 找到鼠标所在的行
        int lineIndex = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            var textLine = lines[i];
            if (docPos.Y >= textLine.Y && docPos.Y < textLine.Y + textLine.Height)
            {
                lineIndex = i;
                break;
            }
        }

        if (lineIndex < 0)
        {
            if (lines.Count > 0 && docPos.Y >= lines[lines.Count - 1].Y)
            {
                lineIndex = lines.Count - 1;
            }
            else
            {
                return null;
            }
        }

        var line = lines[lineIndex];
        using Bitmap bmp = new Bitmap(1, 1);
        using Graphics g = Graphics.FromImage(bmp);

        // 计算字符位置
        int charIndex = 0;
        float targetX = docPos.X;
        float calculatedX = line.StartX;

        if (targetX <= line.StartX)
        {
            charIndex = 0;
        }
        else if (targetX >= line.StartX + line.Width)
        {
            charIndex = line.GetTextLength();
            calculatedX = line.StartX + line.Width;
        }
        else if (line.Runs != null && line.Runs.Count > 0)
        {
            // 使用 Runs 计算精确位置
            int currentCharIndex = 0;
            float currentX = line.StartX;

            foreach (var run in line.Runs)
            {
                float runEndX = currentX + run.Width;
                string runText = run.GetText();

                if (targetX >= currentX && targetX <= runEndX)
                {
                    // 在这个 Run 内查找字符位置
                    using Font runFont = new Font(run.FontFamily, run.FontSize, run.FontStyle);

                    for (int i = 0; i <= runText.Length; i++)
                    {
                        if (i == runText.Length)
                        {
                            charIndex = currentCharIndex + i;
                            calculatedX = runEndX;
                            break;
                        }

                        string textBefore = runText.Substring(0, i);
                        float textWidth = g.MeasureString(textBefore, runFont).Width;
                        float charX = currentX + textWidth;

                        if (charX >= targetX)
                        {
                            // 检查是更接近前一个字符还是后一个字符
                            if (i > 0)
                            {
                                string textBeforePrev = runText.Substring(0, i - 1);
                                float prevWidth = g.MeasureString(textBeforePrev, runFont).Width;
                                float prevX = currentX + prevWidth;
                                float midPoint = (prevX + charX) / 2;

                                if (targetX < midPoint)
                                {
                                    charIndex = currentCharIndex + i - 1;
                                    calculatedX = prevX;
                                }
                                else
                                {
                                    charIndex = currentCharIndex + i;
                                    calculatedX = charX;
                                }
                            }
                            else
                            {
                                charIndex = currentCharIndex + i;
                                calculatedX = charX;
                            }

                            break;
                        }
                    }

                    break;
                }

                currentX = runEndX;
                currentCharIndex += runText.Length;
            }
        }
        else
        {
            // 向后兼容：没有 Runs 的情况（使用第一个 Run 的字体）
            string lineText = line.GetText();
            if (line.Runs != null && line.Runs.Count > 0)
            {
                var firstRun = line.Runs[0];
                using Font font = new Font(firstRun.FontFamily, firstRun.FontSize, firstRun.FontStyle);

                for (int i = 0; i <= lineText.Length; i++)
                {
                    if (i == lineText.Length)
                    {
                        charIndex = i;
                        break;
                    }

                    string textBefore = lineText.Substring(0, i);
                    float textWidth = g.MeasureString(textBefore, font).Width;

                    if (textWidth >= targetX - line.StartX)
                    {
                        if (i > 0)
                        {
                            string textBeforePrev = lineText.Substring(0, i - 1);
                            float prevWidth = g.MeasureString(textBeforePrev, font).Width;
                            float midPoint = (prevWidth + textWidth) / 2;

                            if (targetX - line.StartX < midPoint)
                            {
                                charIndex = i - 1;
                                calculatedX = line.StartX + prevWidth;
                            }
                            else
                            {
                                charIndex = i;
                                calculatedX = line.StartX + textWidth;
                            }
                        }
                        else
                        {
                            charIndex = i;
                            calculatedX = line.StartX + textWidth;
                        }

                        break;
                    }
                }
            }
        }

        return new SelectionPoint
        {
            LineIndex = lineIndex,
            CharIndex = charIndex,
            X = calculatedX,
            Y = line.Y
        };
    }

    private void MDViewer_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isSelecting = true;
            _selectionStart = new Point(e.X, e.Y);
            _selectionStartPoint = FindSelectionPoint(_selectionStart);
            _selectionEnd = _selectionStart;
            _selectionEndPoint = _selectionStartPoint;
            this.Invalidate();
        }
    }

    private void MDViewer_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_isSelecting && e.Button == MouseButtons.Left)
        {
            _selectionEnd = new Point(e.X, e.Y);
            _selectionEndPoint = FindSelectionPoint(_selectionEnd);
            UpdateSelectedText();
            this.Invalidate();
        }
    }

    private void MDViewer_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _isSelecting = false;
            _selectionEnd = new Point(e.X, e.Y);
            _selectionEndPoint = FindSelectionPoint(_selectionEnd);
            UpdateSelectedText();
            this.Invalidate();
        }
    }

    private void MDViewer_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.C && !string.IsNullOrEmpty(_selectedText))
        {
            Clipboard.SetText(_selectedText);
            e.Handled = true;
        }
    }

    private void UpdateSelectedText()
    {
        if (!_selectionStartPoint.HasValue || !_selectionEndPoint.HasValue)
        {
            _selectedText = string.Empty;
            return;
        }

        var start = _selectionStartPoint.Value;
        var end = _selectionEndPoint.Value;

        // 规范化选择点
        if (start.LineIndex > end.LineIndex ||
            (start.LineIndex == end.LineIndex && start.CharIndex > end.CharIndex))
        {
            var temp = start;
            start = end;
            end = temp;
        }

        var lines = _layoutManager.Lines;
        var selectedParts = new List<string>();

        // 遍历选择范围内的所有行
        for (int lineIdx = start.LineIndex; lineIdx <= end.LineIndex && lineIdx < lines.Count; lineIdx++)
        {
            var line = lines[lineIdx];
            string lineText = line.GetText();

            int startChar = 0;
            int endChar = lineText.Length;

            // 确定这一行的选择范围
            if (lineIdx == start.LineIndex)
                startChar = start.CharIndex;
            if (lineIdx == end.LineIndex)
                endChar = end.CharIndex;

            if (startChar < endChar && startChar < lineText.Length)
            {
                string selectedPart = lineText.Substring(startChar,
                    Math.Min(endChar - startChar, lineText.Length - startChar));
                selectedParts.Add(selectedPart);
            }
            else if (lineIdx > start.LineIndex && lineIdx < end.LineIndex)
            {
                // 中间的行，选择全部
                selectedParts.Add(lineText);
            }
        }

        // 对于多行选择，在行之间添加换行符
        _selectedText = string.Join(Environment.NewLine, selectedParts);
    }
}