namespace Griddy.Forms;

public partial class SimpleRichTextBox : Control
{
    // 文本内容
    private SimpleRichString? _content;
    private string _text = string.Empty;
    
    // 字体属性
    private string _fontFamily = "Microsoft Sans Serif";
    private float _fontSize = 9f;
    private Font? _font;
    
    // 光标和选择
    private int _caretPosition = 0;
    private int _selectionStart = 0;
    private int _selectionLength = 0;
    private bool _isSelecting = false;
    private Point _lastMouseDownPoint;
    
    // 换行信息
    private List<LineInfo> _lines = new();
    private int _lineHeight = 0;
    private int _padding = 3;
    private bool _linesDirty = true; // 标记是否需要重新计算换行
    private int _cachedWidth = 0; // 缓存的控件宽度
    
    // 定时器用于光标闪烁
    private System.Windows.Forms.Timer? _caretTimer;
    private bool _caretVisible = true;
    
    // 撤销/重做
    private UndoRedoManager? _undoRedoManager;
    private bool _isUndoRedoOperation = false;
    
    // 查找和替换
    private string _searchText = string.Empty;
    private List<int> _searchMatches = new();
    private int _currentMatchIndex = -1;
    
    // 格式复制
    private RunFormat? _copiedFormat;
    
    // 段落对齐
    public enum ParagraphAlignment
    {
        Left,
        Center,
        Right,
        Justify
    }
    private ParagraphAlignment _alignment = ParagraphAlignment.Left;
    
    // 字体缓存，避免重复创建和销毁字体
    private readonly Dictionary<FontStyle, Font> _fontCache = new Dictionary<FontStyle, Font>();

    public SimpleRichTextBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.UserPaint |
                 ControlStyles.DoubleBuffer |
                 ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable, true);
        
        TabStop = true;
        UpdateFont();
        InitializeCaretTimer();
        _undoRedoManager = new UndoRedoManager();
    }
    
    protected override bool IsInputKey(Keys keyData)
    {
        // 确保方向键、Home、End 等键被识别为输入键
        switch (keyData)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
            case Keys.Home:
            case Keys.End:
            case Keys.Enter:
            case Keys.Delete:
            case Keys.Back:
                return true;
        }
        return base.IsInputKey(keyData);
    }
    
    protected override bool ProcessDialogKey(Keys keyData)
    {
        // 处理方向键等，确保它们不被对话框处理
        switch (keyData)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
            case Keys.Home:
            case Keys.End:
                return false; // 让 OnKeyDown 处理
        }
        return base.ProcessDialogKey(keyData);
    }
    
    public bool CanUndo => _undoRedoManager?.CanUndo ?? false;
    public bool CanRedo => _undoRedoManager?.CanRedo ?? false;
    
    public ParagraphAlignment Alignment
    {
        get => _alignment;
        set
        {
            if (_alignment != value)
            {
                _alignment = value;
                _linesDirty = true;
                Invalidate();
                Update(); // 立即刷新，确保对齐方式立即生效
            }
        }
    }

    /// <summary>
    /// 标准化换行符：将 \r\n 和 \r 统一转换为 \n
    /// </summary>
    private static string NormalizeLineBreaks(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text.Replace("\r\n", "\n").Replace("\r", "\n");
    }

    public new string Text
    {
        get => _text;
        set
        {
            // 标准化换行符：统一使用 \n
            string normalizedValue = NormalizeLineBreaks(value ?? string.Empty);
            if (_text != normalizedValue)
            {
                _text = normalizedValue;
                _caretPosition = Math.Min(_caretPosition, _text.Length);
                _selectionStart = 0;
                _selectionLength = 0;
                _linesDirty = true;
                Invalidate();
            }
        }
    }

    public string FontFamily
    {
        get => _fontFamily;
        set
        {
            if (_fontFamily != value)
            {
                _fontFamily = value;
                UpdateFont();
                _linesDirty = true;
                Invalidate();
            }
        }
    }

    public float FontSize
    {
        get => _fontSize;
        set
        {
            if (_fontSize != value && value > 0)
            {
                _fontSize = value;
                UpdateFont();
                _linesDirty = true;
                Invalidate();
            }
        }
    }

    public SimpleRichString? Content
    {
        get => _content;
        set
        {
            _content = value;
            if (_content != null)
            {
                _text = string.Join("", _content.Runs.Select(r => r.Text));
                _fontFamily = _content.FontFamily;
                _fontSize = _content.FontSize;
                UpdateFont();
            }
            _linesDirty = true;
            Invalidate();
        }
    }
    
    /// <summary>
    /// 清空文本框的所有内容
    /// </summary>
    public void Clear()
    {
        _text = string.Empty;
        _content = null;
        _caretPosition = 0;
        _selectionStart = 0;
        _selectionLength = 0;
        _linesDirty = true;
        Invalidate();
    }

    private void UpdateFont()
    {
        _font?.Dispose();
        _font = new Font(_fontFamily, _fontSize);
        
        // 清除字体缓存并重新创建
        foreach (var cachedFont in _fontCache.Values)
        {
            cachedFont.Dispose();
        }
        _fontCache.Clear();
        
        using (var g = CreateGraphics())
        {
            _lineHeight = (int)Math.Ceiling(g.MeasureString("Ay", _font).Height);
        }
    }
    
    /// <summary>
    /// 获取指定样式的字体（使用缓存）
    /// </summary>
    private Font GetFont(FontStyle style)
    {
        if (!_fontCache.TryGetValue(style, out var font))
        {
            font = new Font(_fontFamily, _fontSize, style);
            _fontCache[style] = font;
        }
        return font;
    }

    private void InitializeCaretTimer()
    {
        _caretTimer = new System.Windows.Forms.Timer();
        _caretTimer.Interval = 500; // 500ms 闪烁间隔
        _caretTimer.Tick += (s, e) =>
        {
            if (Focused)
            {
                _caretVisible = !_caretVisible;
                InvalidateCaret();
            }
        };
        _caretTimer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        if (_font == null) return;
        
        var g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.Clear(BackColor);
        
        // 只在需要时计算换行
        if (_linesDirty || _cachedWidth != Width)
        {
            int availableWidth = Math.Max(1, Width - _padding * 2);
            CalculateLinesCore(g, availableWidth);
            _linesDirty = false;
            _cachedWidth = Width;
        }
        
        // 先绘制文本（支持对齐）
        DrawTextWithAlignment(g);
        
        // 再绘制选择区域（在文本之上，使用混合模式增强可见性）
        DrawSelection(g);
        
        // 绘制光标
        if (Focused && _caretVisible)
        {
            DrawCaret(g);
        }
    }

    private void CalculateLines(Graphics g)
    {
        int availableWidth = Math.Max(1, Width - _padding * 2);
        CalculateLinesCore(g, availableWidth);
    }

    /// <summary>
    /// Lays out lines for measurement or painting. <paramref name="availableWidth"/> is the inner width for wrapping.
    /// </summary>
    private void CalculateLinesCore(Graphics g, int availableWidth)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        _lines.Clear();
        
        if (string.IsNullOrEmpty(_text))
        {
            _lines.Add(new LineInfo { StartIndex = 0, EndIndex = 0, Y = _padding });
            return;
        }
        
        int currentY = _padding;
        int currentIndex = 0;
        
        while (currentIndex < _text.Length)
        {
            int lineEnd = FindLineBreak(g, currentIndex, availableWidth);
            _lines.Add(new LineInfo
            {
                StartIndex = currentIndex,
                EndIndex = lineEnd,
                Y = currentY
            });
            
            currentIndex = lineEnd;
            currentY += _lineHeight;
        }
        
        // 如果文本以换行符结尾，添加一个空行
        if (_text.Length > 0 && _text[_text.Length - 1] == '\n')
        {
            _lines.Add(new LineInfo
            {
                StartIndex = _text.Length,
                EndIndex = _text.Length,
                Y = currentY
            });
        }
    }

    /// <summary>
    /// WinForms preferred size: width follows <paramref name="proposedSize"/>.Width when &gt; 0 (wrapping);
    /// otherwise uses a wide virtual width so the result is the minimum size that fits unwrapped lines.
    /// </summary>
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (_font == null)
            return Size.Empty;

        using Graphics g = CreateGraphics();
        int layoutWidth = proposedSize.Width > 0 ? proposedSize.Width : 16384;
        layoutWidth = Math.Max(layoutWidth, _padding * 2 + 1);
        int availableWidth = Math.Max(1, layoutWidth - _padding * 2);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        CalculateLinesCore(g, availableWidth);

        float maxW = 0f;
        foreach (LineInfo line in _lines)
        {
            int lineEndExcludingNewline = line.EndIndex;
            if (lineEndExcludingNewline > line.StartIndex && lineEndExcludingNewline <= _text.Length &&
                _text[lineEndExcludingNewline - 1] == '\n')
                lineEndExcludingNewline--;
            if (line.StartIndex >= lineEndExcludingNewline)
                continue;

            float lineW;
            if (_content != null && _content.Runs.Count > 0)
                lineW = MeasureTextUpToPosition(g, line.StartIndex, lineEndExcludingNewline);
            else
            {
                string lineText = _text.Substring(line.StartIndex, lineEndExcludingNewline - line.StartIndex);
                var format = new StringFormat(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                lineW = g.MeasureString(lineText, _font!, new SizeF(float.MaxValue, float.MaxValue), format).Width;
            }

            maxW = Math.Max(maxW, lineW);
        }

        int lineCount = Math.Max(1, _lines.Count);
        int h = lineCount * _lineHeight + _padding * 2;
        int w = (int)Math.Ceiling(maxW) + _padding * 2;
        return new Size(Math.Max(1, w), Math.Max(1, h));
    }

    private int FindLineBreak(Graphics g, int startIndex, int maxWidth)
    {
        if (startIndex >= _text.Length) return _text.Length;
        
        // 查找换行符
        int newlineIndex = _text.IndexOf('\n', startIndex);
        if (newlineIndex >= 0)
        {
            return newlineIndex + 1;
        }
        
        // 如果没有换行符，检查是否需要自动换行
        // 对于富文本，需要按 Run 计算宽度
        if (_content != null && _content.Runs.Count > 0)
        {
            return FindLineBreakWithRuns(g, startIndex, maxWidth);
        }
        
        // 普通文本模式 - 使用 StringFormat 与绘制保持一致
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        
        int endIndex = startIndex;
        float currentWidth = 0;
        
        while (endIndex < _text.Length)
        {
            char ch = _text[endIndex];
            if (ch == '\n')
            {
                return endIndex + 1;
            }
            
            // 使用与绘制相同的 StringFormat 测量字符宽度
            float charWidth = g.MeasureString(ch.ToString(), _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
            
            // 只有当累积宽度超过最大宽度时才换行
            if (currentWidth + charWidth > maxWidth && endIndex > startIndex)
            {
                // 找到单词边界（空格或标点）
                int wordBreak = FindWordBreak(endIndex, startIndex);
                if (wordBreak > startIndex)
                {
                    return wordBreak;
                }
                return endIndex;
            }
            
            currentWidth += charWidth;
            endIndex++;
        }
        
        return _text.Length;
    }
    
    private int FindLineBreakWithRuns(Graphics g, int startIndex, int maxWidth)
    {
        if (_content == null) return _text.Length;
        
        // 行的定义：
        // 1. 超过控件宽度，换行
        // 2. 文本内有换行符
        // 允许 Run 跨多行，允许一行包含多个 Run 的部分
        
        float currentWidth = 0;
        int currentIndex = startIndex;
        
        // 找到起始位置对应的 run
        int textIndex = 0;
        int runIndex = 0;
        for (int i = 0; i < _content.Runs.Count; i++)
        {
            if (textIndex + _content.Runs[i].Text.Length > startIndex)
            {
                runIndex = i;
                break;
            }
            textIndex += _content.Runs[i].Text.Length;
        }
        
        // 使用 StringFormat 提高测量精度
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        
        // 逐字符测量，允许在 Run 内部换行
        while (currentIndex < _text.Length && runIndex < _content.Runs.Count)
        {
            var run = _content.Runs[runIndex];
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            // 如果当前位置已经超出当前 Run，移动到下一个 Run
            if (currentIndex >= runEnd)
            {
                textIndex = runEnd;
                runIndex++;
                continue;
            }
            
            // 如果当前位置在当前 Run 之前，移动到 Run 的开始
            if (currentIndex < runStart)
            {
                currentIndex = runStart;
            }
            
            // 在当前 Run 内逐字符测量
            while (currentIndex < runEnd && currentIndex < _text.Length)
            {
                char ch = _text[currentIndex];
                
                // 检查换行符 - 行的定义之一
                if (ch == '\n')
                {
                    return currentIndex + 1;
                }
                
                // 测量当前字符的宽度
                var runFont = new Font(_fontFamily, _fontSize, run.FontStyle);
                float charWidth = g.MeasureString(ch.ToString(), runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                runFont.Dispose();
                
                // 检查是否超过最大宽度 - 行的定义之二
                if (currentWidth + charWidth > maxWidth && currentIndex > startIndex)
                {
                    // 找到单词边界
                    int wordBreak = FindWordBreak(currentIndex, startIndex);
                    if (wordBreak > startIndex)
                    {
                        return wordBreak;
                    }
                    return currentIndex;
                }
                
                currentWidth += charWidth;
                currentIndex++;
            }
            
            // 移动到下一个 Run
            textIndex = runEnd;
            runIndex++;
        }
        
        return _text.Length;
    }

    private int FindWordBreak(int position, int lineStart)
    {
        // 向前查找空格或标点符号
        for (int i = position - 1; i > lineStart; i--)
        {
            char ch = _text[i];
            if (char.IsWhiteSpace(ch) || char.IsPunctuation(ch))
            {
                return i + 1;
            }
        }
        return position;
    }

    private void DrawText(Graphics g)
    {
        if (_content != null && _content.Runs.Count > 0)
        {
            // 使用 RichString 绘制
            DrawRichText(g);
        }
        else
        {
            // 使用普通文本绘制
            DrawPlainText(g);
        }
    }

    private void DrawPlainText(Graphics g)
    {
        // 使用 StringFormat 提高测量精度，与测量保持一致
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        
        foreach (var line in _lines)
        {
            // 空行（StartIndex == EndIndex）不绘制
            if (line.StartIndex >= _text.Length || line.StartIndex == line.EndIndex) continue;
            
            int length = Math.Min(line.EndIndex - line.StartIndex, _text.Length - line.StartIndex);
            if (length > 0)
            {
                string lineText = _text.Substring(line.StartIndex, length);
                // 排除换行符
                if (lineText.EndsWith("\n"))
                {
                    lineText = lineText.Substring(0, lineText.Length - 1);
                }
                
                // 空行不绘制任何内容
                if (lineText.Length > 0)
                {
                    g.DrawString(lineText, _font, new SolidBrush(ForeColor), _padding, line.Y, format);
                }
            }
        }
    }

    private void DrawRichText(Graphics g)
    {
        if (_content == null) return;
        
        foreach (var line in _lines)
        {
            // 空行（StartIndex == EndIndex）不绘制
            if (line.StartIndex >= _text.Length || line.StartIndex == line.EndIndex) continue;
            
            float x = _padding;
            int textIndex = 0;
            
            // 找到这一行开始位置对应的 run
            int runIndex = 0;
            for (int i = 0; i < _content.Runs.Count; i++)
            {
                if (textIndex + _content.Runs[i].Text.Length > line.StartIndex)
                {
                    runIndex = i;
                    break;
                }
                textIndex += _content.Runs[i].Text.Length;
            }
            
            // 计算当前 run 在文本中的起始位置
            int currentRunStart = 0;
            for (int i = 0; i < runIndex; i++)
            {
                currentRunStart += _content.Runs[i].Text.Length;
            }
            
            // 绘制这一行的所有 run
            while (runIndex < _content.Runs.Count && textIndex < line.EndIndex)
            {
                var run = _content.Runs[runIndex];
                int runStart = currentRunStart;
                int runEnd = currentRunStart + run.Text.Length;
                
                // 计算这个 run 在当前行中需要显示的部分
                int displayStart = Math.Max(line.StartIndex, runStart);
                // 如果 line.EndIndex 指向换行符，需要排除它
                int lineEndExcludingNewline = line.EndIndex;
                if (lineEndExcludingNewline > line.StartIndex && 
                    lineEndExcludingNewline <= _text.Length && 
                    _text[lineEndExcludingNewline - 1] == '\n')
                {
                    lineEndExcludingNewline = lineEndExcludingNewline - 1;
                }
                int displayEnd = Math.Min(lineEndExcludingNewline, runEnd);
                
                if (displayStart < displayEnd)
                {
                    int runOffset = displayStart - runStart;
                    int displayLength = displayEnd - displayStart;
                    string displayText = run.Text.Substring(runOffset, displayLength);
                    
                    // 如果文本为空（空行），跳过绘制
                    if (string.IsNullOrEmpty(displayText))
                    {
                        textIndex = runEnd;
                        currentRunStart = runEnd;
                        runIndex++;
                        continue;
                    }
                    
                    // 绘制文本
                    var textColor = run.TextColor ?? ForeColor;
                    var runFont = GetFont(run.FontStyle); // 使用缓存的字体
                    // 使用 StringFormat 提高测量精度，与测量保持一致
                    var format = new StringFormat(StringFormat.GenericTypographic);
                    format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                    
                    // 先测量文本宽度（排除换行符后的文本）
                    float textWidth = g.MeasureString(displayText, runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                    
                    // 绘制背景
                    if (run.BackgroundColor.HasValue)
                    {
                        g.FillRectangle(new SolidBrush(run.BackgroundColor.Value), 
                            x, line.Y, textWidth, _lineHeight);
                    }
                    
                    g.DrawString(displayText, runFont, new SolidBrush(textColor), x, line.Y, format);
                    // 不需要 Dispose，因为使用的是缓存的字体
                    
                    x += textWidth;
                }
                
                textIndex = runEnd;
                currentRunStart = runEnd;
                runIndex++;
            }
        }
    }

    private void DrawSelection(Graphics g)
    {
        if (_selectionLength == 0) return;
        
        // 使用混合模式绘制选择区域，使其在有背景色的文本上也能清晰可见
        // 使用 ColorBlend 创建渐变效果，或者使用更不透明的颜色
        var selectionBrush = new SolidBrush(Color.FromArgb(150, SystemColors.Highlight));
        var selectionPen = new Pen(Color.FromArgb(200, SystemColors.Highlight), 1.5f);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        
        // 使用混合模式增强可见性
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
        
        foreach (var line in _lines)
        {
            int lineStart = Math.Max(line.StartIndex, _selectionStart);
            int lineEnd = Math.Min(line.EndIndex, _selectionStart + _selectionLength);
            
            if (lineStart < lineEnd)
            {
                // 计算行的起始 X 位置（考虑对齐方式）
                string lineText = _text.Substring(line.StartIndex, Math.Min(line.EndIndex - line.StartIndex, _text.Length - line.StartIndex));
                float lineStartX = CalculateLineX(line, lineText, g);
                
                float x;
                float width;
                
                // 如果使用富文本，需要按 Run 计算位置
                if (_content != null && _content.Runs.Count > 0)
                {
                    x = lineStartX + MeasureTextUpToPosition(g, line.StartIndex, lineStart);
                    width = MeasureTextUpToPosition(g, lineStart, lineEnd);
                }
                else
                {
                    string beforeSelection = _text.Substring(line.StartIndex, lineStart - line.StartIndex);
                    string selectionText = _text.Substring(lineStart, lineEnd - lineStart);
                    // 使用 StringFormat 提高测量精度
                    var format = new StringFormat(StringFormat.GenericTypographic);
                    format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                    x = lineStartX + g.MeasureString(beforeSelection, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                    width = g.MeasureString(selectionText, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                }
                
                // 检查选择区域是否包含有背景色的文本
                bool hasBackgroundColor = false;
                if (_content != null && _content.Runs.Count > 0)
                {
                    int textIndex = 0;
                    for (int i = 0; i < _content.Runs.Count; i++)
                    {
                        var run = _content.Runs[i];
                        int runStart = textIndex;
                        int runEnd = textIndex + run.Text.Length;
                        
                        if (runEnd <= lineStart)
                        {
                            textIndex = runEnd;
                            continue;
                        }
                        
                        if (runStart >= lineEnd)
                        {
                            break;
                        }
                        
                        // 检查 Run 是否与选择区域有交集
                        if (runStart < lineEnd && runEnd > lineStart)
                        {
                            if (run.BackgroundColor.HasValue && run.BackgroundColor.Value != Color.Transparent)
                            {
                                hasBackgroundColor = true;
                                break;
                            }
                        }
                        
                        textIndex = runEnd;
                    }
                }
                
                // 绘制选择背景（使用更不透明的颜色）
                g.FillRectangle(selectionBrush, x, line.Y, width, _lineHeight);
                
                // 如果有背景色的文本，绘制边框以增强可见性
                if (hasBackgroundColor)
                {
                    g.DrawRectangle(selectionPen, x, line.Y, width, _lineHeight);
                }
            }
        }
        
        selectionBrush.Dispose();
        selectionPen.Dispose();
    }

    private void DrawCaret(Graphics g)
    {
        var caretPos = GetCaretPosition();
        if (caretPos.HasValue)
        {
            g.DrawLine(new Pen(ForeColor), 
                caretPos.Value.X, caretPos.Value.Y,
                caretPos.Value.X, caretPos.Value.Y + _lineHeight);
        }
    }

    private Point? GetCaretPosition()
    {
        EnsureLinesCalculated();
        
        // 确保光标位置有效
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        
        foreach (var line in _lines)
        {
            // 光标位置在行的开始和结束之间（包括开始和结束位置）
            // 注意：EndIndex 可能包含换行符，所以需要检查光标是否在行的范围内
            if (_caretPosition >= line.StartIndex && _caretPosition <= line.EndIndex)
            {
                int beforeCaretLength = _caretPosition - line.StartIndex;
                string beforeCaret = beforeCaretLength > 0 
                    ? _text.Substring(line.StartIndex, beforeCaretLength)
                    : string.Empty;
                
                using (var g = CreateGraphics())
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    
                    // 计算行的起始 X 位置（考虑对齐方式）
                    // 计算实际显示的文本（排除换行符）
                    int displayLength = line.EndIndex - line.StartIndex;
                    if (displayLength > 0 && _text[line.StartIndex + displayLength - 1] == '\n')
                    {
                        displayLength--; // 排除换行符
                    }
                    string lineText = displayLength > 0 
                        ? _text.Substring(line.StartIndex, Math.Min(displayLength, _text.Length - line.StartIndex))
                        : string.Empty;
                    float lineStartX = CalculateLineX(line, lineText, g);
                    
                    // 如果使用富文本，需要按 Run 计算位置
                    if (_content != null && _content.Runs.Count > 0)
                    {
                        float x = lineStartX + MeasureTextUpToPosition(g, line.StartIndex, _caretPosition);
                        return new Point((int)x, line.Y);
                    }
                    else
                    {
                        // 使用 StringFormat 提高测量精度
                        var format = new StringFormat(StringFormat.GenericTypographic);
                        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                        float x = lineStartX + g.MeasureString(beforeCaret, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                        return new Point((int)x, line.Y);
                    }
                }
            }
        }
        
        // 如果光标在最后一行之后，返回最后一行末尾的位置
        if (_lines.Count > 0 && _caretPosition > _lines[_lines.Count - 1].EndIndex)
        {
            var lastLine = _lines[_lines.Count - 1];
            int displayLength = lastLine.EndIndex - lastLine.StartIndex;
            if (displayLength > 0 && _text[lastLine.StartIndex + displayLength - 1] == '\n')
            {
                displayLength--; // 排除换行符
            }
            string lastLineText = displayLength > 0 
                ? _text.Substring(lastLine.StartIndex, Math.Min(displayLength, _text.Length - lastLine.StartIndex))
                : string.Empty;
            using (var g = CreateGraphics())
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                float lineStartX = CalculateLineX(lastLine, lastLineText, g);
                // 使用 StringFormat 提高测量精度
                var format = new StringFormat(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                float x = lineStartX + g.MeasureString(lastLineText, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                return new Point((int)x, lastLine.Y);
            }
        }
        
        // 如果光标位置不在任何行中，尝试找到最接近的行
        if (_lines.Count > 0)
        {
            // 如果光标在第一行之前
            if (_caretPosition < _lines[0].StartIndex)
            {
                var firstLine = _lines[0];
                string firstLineText = firstLine.StartIndex < _text.Length 
                    ? _text.Substring(firstLine.StartIndex, Math.Min(firstLine.EndIndex - firstLine.StartIndex, _text.Length - firstLine.StartIndex))
                    : string.Empty;
                using (var g = CreateGraphics())
                {
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    float lineStartX = CalculateLineX(firstLine, firstLineText, g);
                    return new Point((int)lineStartX, firstLine.Y);
                }
            }
            
            // 查找光标位置在哪两行之间
            for (int i = 0; i < _lines.Count - 1; i++)
            {
                if (_caretPosition > _lines[i].EndIndex && _caretPosition < _lines[i + 1].StartIndex)
                {
                    // 光标在两行之间，应该显示在下一行的开始
                    var nextLine = _lines[i + 1];
                    string nextLineText = nextLine.StartIndex < _text.Length 
                        ? _text.Substring(nextLine.StartIndex, Math.Min(nextLine.EndIndex - nextLine.StartIndex, _text.Length - nextLine.StartIndex))
                        : string.Empty;
                    using (var g = CreateGraphics())
                    {
                        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                        float lineStartX = CalculateLineX(nextLine, nextLineText, g);
                        return new Point((int)lineStartX, nextLine.Y);
                    }
                }
            }
        }
        
        return null;
    }
    
    private float MeasureTextUpToPosition(Graphics g, int startIndex, int endIndex)
    {
        if (_content == null || _content.Runs.Count == 0) return 0;
        
        float width = 0;
        int textIndex = 0;
        
        foreach (var run in _content.Runs)
        {
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            if (runEnd <= startIndex)
            {
                textIndex = runEnd;
                continue;
            }
            
            if (runStart >= endIndex)
            {
                break;
            }
            
            int measureStart = Math.Max(startIndex, runStart);
            int measureEnd = Math.Min(endIndex, runEnd);
            
            if (measureStart < measureEnd)
            {
                int offset = measureStart - runStart;
                int length = measureEnd - measureStart;
                string measureText = run.Text.Substring(offset, length);
                
                var runFont = new Font(_fontFamily, _fontSize, run.FontStyle);
                // 使用 StringFormat 提高测量精度
                var format = new StringFormat(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                width += g.MeasureString(measureText, runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                runFont.Dispose();
            }
            
            textIndex = runEnd;
        }
        
        return width;
    }

    private void InvalidateCaret()
    {
        var caretPos = GetCaretPosition();
        if (caretPos.HasValue)
        {
            Invalidate(new Rectangle(caretPos.Value.X - 1, caretPos.Value.Y, 3, _lineHeight));
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        
        if (e.Button == MouseButtons.Left)
        {
            _isSelecting = true;
            _lastMouseDownPoint = e.Location;
            int newPosition = GetPositionFromPoint(e.Location);
            _caretPosition = newPosition;
            _selectionStart = newPosition;
            _selectionLength = 0;
            _caretVisible = true;
            Invalidate();
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        
        if (_isSelecting && e.Button == MouseButtons.Left)
        {
            int newPosition = GetPositionFromPoint(e.Location);
            if (newPosition != _caretPosition)
            {
                _caretPosition = newPosition;
                
                if (newPosition < _selectionStart)
                {
                    _selectionLength = _selectionStart - newPosition;
                    _selectionStart = newPosition;
                }
                else
                {
                    _selectionLength = newPosition - _selectionStart;
                }
                
                _caretVisible = true;
                Invalidate();
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isSelecting = false;
    }

    private int GetPositionFromPoint(Point point)
    {
        // 确保换行信息已计算
        EnsureLinesCalculated();
        
        if (_lines.Count == 0) return 0;
        
        // 找到对应的行
        int lineIndex = -1;
        for (int i = 0; i < _lines.Count; i++)
        {
            if (point.Y >= _lines[i].Y && point.Y < _lines[i].Y + _lineHeight)
            {
                lineIndex = i;
                break;
            }
        }
        
        if (lineIndex < 0)
        {
            if (point.Y < _lines[0].Y)
                return 0;
            else
                return _text.Length;
        }
        
        var line = _lines[lineIndex];
        
        // 计算行的起始 X 位置（考虑对齐方式）
        using (var g = CreateGraphics())
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            
            string lineText = _text.Substring(line.StartIndex, Math.Min(line.EndIndex - line.StartIndex, _text.Length - line.StartIndex));
            float lineStartX = CalculateLineX(line, lineText, g);
            
            // 如果点击位置在行开始之前，返回行开始位置
            if (point.X < lineStartX)
            {
                return line.StartIndex;
            }
            
            // 计算相对于行开始的 X 位置
            int relativeX = (int)(point.X - lineStartX);
            
            // 如果使用富文本，使用专门的查找方法
            if (_content != null && _content.Runs.Count > 0)
            {
                return FindPositionAtXWithRuns(g, line, relativeX);
            }
            
            // 普通文本模式 - 使用更精确的测量方法
            return FindPositionAtXPlainText(g, line, relativeX);
        }
    }
    
    private int FindPositionAtXPlainText(Graphics g, LineInfo line, int targetX)
    {
        // 使用字符串测量而不是逐字符测量，更准确
        int lineLength = Math.Min(line.EndIndex - line.StartIndex, _text.Length - line.StartIndex);
        if (lineLength <= 0) return line.StartIndex;
        
        string lineText = _text.Substring(line.StartIndex, lineLength);
        
        // 使用 StringFormat 提高测量精度
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        
        // 如果目标X在行末尾之后，返回行结束位置
        float totalWidth = g.MeasureString(lineText, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
        if (targetX >= totalWidth)
        {
            return Math.Min(line.EndIndex, _text.Length);
        }
        
        // 使用累积宽度测量，更准确
        float x = 0;
        int charIndex = line.StartIndex;
        
        while (charIndex < line.EndIndex && charIndex < _text.Length)
        {
            // 测量从行开始到当前字符的宽度
            string textToChar = _text.Substring(line.StartIndex, charIndex - line.StartIndex + 1);
            float widthToChar = g.MeasureString(textToChar, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
            
            // 测量到当前字符之前的宽度
            float widthBeforeChar = x;
            
            // 当前字符的宽度
            float charWidth = widthToChar - widthBeforeChar;
            
            // 如果点击位置在当前字符的左半部分，返回当前字符位置
            // 如果点击位置在当前字符的右半部分，继续下一个字符
            float charMidPoint = widthBeforeChar + charWidth / 2;
            
            if (targetX < charMidPoint)
            {
                return charIndex;
            }
            
            x = widthToChar;
            charIndex++;
        }
        
        // 如果点击位置在行末尾之后，返回行结束位置
        return Math.Min(line.EndIndex, _text.Length);
    }
    
    private void EnsureLinesCalculated()
    {
        if (_linesDirty || _cachedWidth != Width)
        {
            using (var g = CreateGraphics())
            {
                int availableWidth = Math.Max(1, Width - _padding * 2);
                CalculateLinesCore(g, availableWidth);
                _linesDirty = false;
                _cachedWidth = Width;
            }
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
       
        bool handled = false;
        
        switch (e.KeyCode)
        {
            case Keys.Left:
                MoveCaret(-1, e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Right:
                MoveCaret(1, e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Up:
                MoveCaretVertical(-1, e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Down:
                MoveCaretVertical(1, e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Home:
                MoveCaretToLineStart(e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.End:
                MoveCaretToLineEnd(e.Shift);
                handled = true;
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Z when e.Control && !e.Shift:
                // Ctrl+Z 撤销
                Undo();
                handled = true;
                break;
            case Keys.Y when e.Control:
            case Keys.Z when e.Control && e.Shift:
                // Ctrl+Y 或 Ctrl+Shift+Z 重做
                Redo();
                handled = true;
                break;
            case Keys.F when e.Control:
                // Ctrl+F 查找
                ShowFindDialog();
                handled = true;
                break;
            case Keys.H when e.Control:
                // Ctrl+H 查找替换
                ShowFindReplaceDialog();
                handled = true;
                break;
            case Keys.R when e.Control && e.Shift:
                // Ctrl+Shift+R 复制格式
                CopyFormat();
                handled = true;
                break;
            case Keys.T when e.Control && e.Shift:
                // Ctrl+Shift+T 粘贴格式
                PasteFormat();
                handled = true;
                break;
            case Keys.Enter:
                // 回车键插入换行
                InsertText("\n");
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            case Keys.Delete:
                if (_selectionLength > 0)
                {
                    DeleteSelection();
                }
                else if (_caretPosition < _text.Length)
                {
                    DeleteCharacterAt(_caretPosition, true);
                }
                handled = true;
                break;
            case Keys.Back:
                if (_selectionLength > 0)
                {
                    DeleteSelection();
                }
                else if (_caretPosition > 0)
                {
                    DeleteCharacterAt(_caretPosition - 1, true);
                    _caretPosition--;
                }
                handled = true;
                break;
        }
        
        if (handled)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        
        // 回车键已经在 OnKeyDown 中处理（会设置 SuppressKeyPress），这里不再处理
        if (e.KeyChar == '\r' || e.KeyChar == '\n')
        {
            e.Handled = true;
            return;
        }
        
        // 其他控制字符不处理
        if (char.IsControl(e.KeyChar))
        {
            return;
        }
        
        // 处理普通字符
        InsertText(e.KeyChar.ToString());
        e.Handled = true;
    }

    private void InsertText(string text)
    {
        if (_isUndoRedoOperation)
        {
            // 撤销/重做操作中，直接执行插入
            DoInsertText(text);
            return;
        }
        
        // 记录撤销信息
        int insertPosition = _caretPosition;
        int oldSelectionStart = _selectionStart;
        int oldSelectionLength = _selectionLength;
        
        if (_selectionLength > 0)
        {
            DeleteSelection();
        }
        
        // 执行插入
        DoInsertText(text);
        
        // 创建撤销命令
        if (_undoRedoManager != null)
        {
            var command = new InsertTextCommand(this, text, insertPosition, oldSelectionStart, oldSelectionLength);
            _undoRedoManager.Execute(command);
        }
    }

    private void DoInsertText(string text)
    {
        // 标准化换行符：统一使用 \n
        text = NormalizeLineBreaks(text);
        
        // 如果使用富文本，需要找到光标位置的 Run 并继承格式
        if (_content != null && _content.Runs.Count > 0)
        {
            InsertTextWithFormat(text);
        }
        else
        {
            // 如果还没有 _content，创建它并使用默认格式
            if (_content == null)
            {
                _content = new SimpleRichString(_fontFamily, _fontSize)
                {
                    FontColor = ForeColor,
                    FontStyle = FontStyle.Regular,
                    BackgroundColor = BackColor
                };
            }
            
            // 创建新的 Run 使用 SimpleRichString 的默认格式
            var newRun = new SimpleRichString.Run(text, _content.FontStyle)
            {
                TextColor = _content.FontColor,
                BackgroundColor = _content.BackgroundColor
            };
            _content.Runs.Add(newRun);
            _text = string.Join("", _content.Runs.Select(r => r.Text));
        }
        
        _caretPosition += text.Length;
        _selectionStart = _caretPosition;
        _selectionLength = 0;
        _caretVisible = true;
        _linesDirty = true;
        Invalidate();
    }
    
    private void InsertTextWithFormat(string text)
    {
        if (_content == null) return;
        
        // 找到光标位置对应的 Run
        int textIndex = 0;
        int targetRunIndex = -1;
        int insertOffset = 0;
        
        for (int i = 0; i < _content.Runs.Count; i++)
        {
            var run = _content.Runs[i];
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            if (_caretPosition >= runStart && _caretPosition <= runEnd)
            {
                targetRunIndex = i;
                insertOffset = _caretPosition - runStart;
                break;
            }
            
            textIndex = runEnd;
        }
        
        if (targetRunIndex >= 0)
        {
            // 找到对应的 Run，使用相同的格式
            var targetRun = _content.Runs[targetRunIndex];
            
            // 如果插入位置在 Run 的中间，需要分割 Run
            if (insertOffset > 0 && insertOffset < targetRun.Text.Length)
            {
                // 分割 Run：第一部分保持不变，第二部分移到后面
                string firstPart = targetRun.Text.Substring(0, insertOffset);
                string secondPart = targetRun.Text.Substring(insertOffset);
                
                // 更新当前 Run 为第一部分
                targetRun.Text = firstPart;
                
                // 创建新的 Run 用于插入的文本
                var newRun = new SimpleRichString.Run(text, targetRun.FontStyle)
                {
                    TextColor = targetRun.TextColor,
                    BackgroundColor = targetRun.BackgroundColor
                };
                
                // 创建新的 Run 用于第二部分
                var secondRun = new SimpleRichString.Run(secondPart, targetRun.FontStyle)
                {
                    TextColor = targetRun.TextColor,
                    BackgroundColor = targetRun.BackgroundColor
                };
                
                // 插入新的 Run
                _content.Runs.Insert(targetRunIndex + 1, newRun);
                _content.Runs.Insert(targetRunIndex + 2, secondRun);
            }
            else if (insertOffset == 0)
            {
                // 插入在 Run 的开始位置
                var newRun = new SimpleRichString.Run(text, targetRun.FontStyle)
                {
                    TextColor = targetRun.TextColor,
                    BackgroundColor = targetRun.BackgroundColor
                };
                _content.Runs.Insert(targetRunIndex, newRun);
            }
            else
            {
                // 插入在 Run 的结束位置
                // 如果插入的是换行符，创建新的 Run；否则追加到当前 Run
                if (text == "\n")
                {
                    var newRun = new SimpleRichString.Run(text, targetRun.FontStyle)
                    {
                        TextColor = targetRun.TextColor,
                        BackgroundColor = targetRun.BackgroundColor
                    };
                    _content.Runs.Insert(targetRunIndex + 1, newRun);
                }
                else
                {
                    targetRun.Text += text;
                }
            }
        }
        else
        {
            // 如果找不到对应的 Run（光标在文本末尾），使用最后一个 Run 的格式，或使用 SimpleRichString 的默认格式
            SimpleRichString.Run? lastRun = _content.Runs.Count > 0 ? _content.Runs[_content.Runs.Count - 1] : null;
            
            var newRun = new SimpleRichString.Run(text, lastRun?.FontStyle ?? _content.FontStyle)
            {
                TextColor = lastRun?.TextColor ?? _content.FontColor,
                BackgroundColor = lastRun?.BackgroundColor ?? _content.BackgroundColor
            };
            _content.Runs.Add(newRun);
        }
        
        // 更新 _text
        _text = string.Join("", _content.Runs.Select(r => r.Text));
    }
    
    private void DeleteCharacterAt(int position, bool recordUndo = false)
    {
        if (_isUndoRedoOperation)
        {
            // 撤销/重做操作中，直接执行删除
            DoDeleteCharacterAt(position);
            return;
        }
        
        // 记录撤销信息
        string deletedChar = position < _text.Length ? _text[position].ToString() : "";
        SimpleRichString? deletedContent = null;
        
        if (recordUndo && _undoRedoManager != null)
        {
            deletedContent = _content != null ? CloneContent(_content) : null;
        }
        
        // 执行删除
        DoDeleteCharacterAt(position);
        
        // 创建撤销命令
        if (recordUndo && _undoRedoManager != null)
        {
            var command = new DeleteTextCommand(this, deletedChar, position, deletedContent);
            _undoRedoManager.Execute(command);
        }
    }
    
    private void DoDeleteCharacterAt(int position)
    {
        if (_content == null)
        {
            // 普通文本模式
            if (position >= 0 && position < _text.Length)
            {
                _text = _text.Remove(position, 1);
            }
            _linesDirty = true;
            Invalidate();
            return;
        }
        
        int textIndex = 0;
        
        for (int i = 0; i < _content.Runs.Count; i++)
        {
            var run = _content.Runs[i];
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            if (position >= runStart && position < runEnd)
            {
                int offset = position - runStart;
                if (run.Text.Length > 1)
                {
                    run.Text = run.Text.Remove(offset, 1);
                }
                else
                {
                    // Run 只有一个字符，删除整个 Run
                    _content.Runs.RemoveAt(i);
                }
                break;
            }
            
            textIndex = runEnd;
        }
        
        // 清理空的 Run
        _content.Runs.RemoveAll(r => string.IsNullOrEmpty(r.Text));
        
        // 更新 _text
        _text = string.Join("", _content.Runs.Select(r => r.Text));
        _linesDirty = true;
        Invalidate();
    }

    private void DeleteSelection()
    {
        if (_selectionLength > 0)
        {
            if (_isUndoRedoOperation)
            {
                // 撤销/重做操作中，直接执行
                DoDeleteSelection();
                return;
            }
            
            // 记录撤销信息
            int deletePosition = _selectionStart;
            int deleteLength = _selectionLength;
            string deletedText = _text.Substring(_selectionStart, _selectionLength);
            SimpleRichString? deletedContent = _content != null ? CloneContent(_content) : null;
            
            // 执行删除
            DoDeleteSelection();
            
            // 创建撤销命令
            if (_undoRedoManager != null)
            {
                var command = new DeleteTextCommand(this, deletedText, deletePosition, deletedContent);
                _undoRedoManager.Execute(command);
            }
        }
    }
    
    private void DoDeleteSelection()
    {
        if (_selectionLength > 0)
        {
            // 如果使用富文本，需要更新 Run
            if (_content != null && _content.Runs.Count > 0)
            {
                DeleteSelectionFromRuns();
            }
            else
            {
                _text = _text.Remove(_selectionStart, _selectionLength);
            }
            
            _caretPosition = _selectionStart;
            _selectionStart = _caretPosition;
            _selectionLength = 0;
            _caretVisible = true;
            _linesDirty = true;
            Invalidate();
        }
    }
    
    private void DeleteSelectionFromRuns()
    {
        if (_content == null) return;
        
        int textIndex = 0;
        int selectionEnd = _selectionStart + _selectionLength;
        var runsToRemove = new List<int>();
        var runsToModify = new List<(int index, int newStart, int newLength)>();
        
        for (int i = 0; i < _content.Runs.Count; i++)
        {
            var run = _content.Runs[i];
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            if (runEnd <= _selectionStart)
            {
                // Run 完全在选择之前，跳过
                textIndex = runEnd;
                continue;
            }
            
            if (runStart >= selectionEnd)
            {
                // Run 完全在选择之后，结束
                break;
            }
            
            // Run 与选择区域有交集
            if (runStart < _selectionStart && runEnd > selectionEnd)
            {
                // Run 包含整个选择区域，需要分割
                int beforeLength = _selectionStart - runStart;
                int afterStart = selectionEnd - runStart;
                string beforeText = run.Text.Substring(0, beforeLength);
                string afterText = run.Text.Substring(afterStart);
                
                run.Text = beforeText;
                if (!string.IsNullOrEmpty(afterText))
                {
                    var newRun = new SimpleRichString.Run(afterText, run.FontStyle)
                    {
                        TextColor = run.TextColor,
                        BackgroundColor = run.BackgroundColor
                    };
                    _content.Runs.Insert(i + 1, newRun);
                }
                break;
            }
            else if (runStart < _selectionStart)
            {
                // Run 的开始在选择之前，需要截断
                int keepLength = _selectionStart - runStart;
                run.Text = run.Text.Substring(0, keepLength);
            }
            else if (runEnd > selectionEnd)
            {
                // Run 的结束在选择之后，需要截断开始部分
                int removeLength = selectionEnd - runStart;
                run.Text = run.Text.Substring(removeLength);
                break;
            }
            else
            {
                // Run 完全在选择区域内，标记为删除
                runsToRemove.Add(i);
            }
            
            textIndex = runEnd;
        }
        
        // 从后往前删除，避免索引变化
        for (int i = runsToRemove.Count - 1; i >= 0; i--)
        {
            _content.Runs.RemoveAt(runsToRemove[i]);
        }
        
        // 清理空的 Run
        _content.Runs.RemoveAll(r => string.IsNullOrEmpty(r.Text));
        
        // 更新 _text
        _text = string.Join("", _content.Runs.Select(r => r.Text));
    }

    private void MoveCaret(int direction, bool extendSelection)
    {
        // 确保换行信息已计算（用于垂直移动时的准备）
        EnsureLinesCalculated();
        
        // 确保光标位置有效
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        
        int newPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition + direction));
        
        // 如果位置没有改变，不执行任何操作
        if (newPosition == _caretPosition)
        {
            return;
        }
        
        if (extendSelection)
        {
            if (_selectionLength == 0)
            {
                _selectionStart = _caretPosition;
            }
            
            if (newPosition < _selectionStart)
            {
                _selectionLength = _selectionStart - newPosition;
                _selectionStart = newPosition;
            }
            else
            {
                _selectionLength = newPosition - _selectionStart;
            }
        }
        else
        {
            _selectionStart = newPosition;
            _selectionLength = 0;
        }
        
        _caretPosition = newPosition;
        _caretVisible = true;
        
        // 强制刷新显示
        Invalidate();
        Update(); // 立即刷新，确保光标位置更新可见
    }

    private void MoveCaretVertical(int direction, bool extendSelection)
    {
        // 确保换行信息已计算
        EnsureLinesCalculated();
        
        // 如果文本为空或没有行，无法移动
        if (_lines.Count == 0 || string.IsNullOrEmpty(_text))
        {
            return;
        }
        
        // 确保光标位置有效
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        
        // 找到当前行
        int currentLineIndex = -1;
        for (int i = 0; i < _lines.Count; i++)
        {
            // 光标位置在行的开始和结束之间（包括结束位置）
            if (_caretPosition >= _lines[i].StartIndex && _caretPosition <= _lines[i].EndIndex)
            {
                currentLineIndex = i;
                break;
            }
        }
        
        if (currentLineIndex < 0)
        {
            // 如果找不到当前行，尝试找到最接近的行
            if (_lines.Count > 0)
            {
                if (_caretPosition < _lines[0].StartIndex)
                {
                    currentLineIndex = 0;
                }
                else if (_caretPosition >= _lines[_lines.Count - 1].EndIndex)
                {
                    currentLineIndex = _lines.Count - 1;
                }
                else
                {
                    // 查找最接近的行
                    for (int i = 0; i < _lines.Count - 1; i++)
                    {
                        if (_caretPosition >= _lines[i].EndIndex && _caretPosition < _lines[i + 1].StartIndex)
                        {
                            currentLineIndex = i;
                            break;
                        }
                    }
                }
            }
            if (currentLineIndex < 0)
            {
                // 如果还是找不到，使用第一行或最后一行
                currentLineIndex = direction < 0 ? 0 : _lines.Count - 1;
            }
        }
        
        int targetLineIndex = currentLineIndex + direction;
        if (targetLineIndex < 0)
        {
            // 移动到文本开始
            MoveCaretToPosition(0, extendSelection);
            return;
        }
        if (targetLineIndex >= _lines.Count)
        {
            // 移动到文本结束
            MoveCaretToPosition(_text.Length, extendSelection);
            return;
        }
        
        // 计算当前行内的 X 位置
        var currentLine = _lines[currentLineIndex];
        
        using (var g = CreateGraphics())
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            
            // 计算当前行的起始 X 位置（考虑对齐方式）
            string currentLineText = _text.Substring(currentLine.StartIndex, Math.Min(currentLine.EndIndex - currentLine.StartIndex, _text.Length - currentLine.StartIndex));
            float currentLineStartX = CalculateLineX(currentLine, currentLineText, g);
            
            float currentX;
            // 如果使用富文本，需要按 Run 计算位置
            if (_content != null && _content.Runs.Count > 0)
            {
                currentX = MeasureTextUpToPosition(g, currentLine.StartIndex, _caretPosition);
            }
            else
            {
                int caretOffset = Math.Max(0, Math.Min(_caretPosition - currentLine.StartIndex, currentLine.EndIndex - currentLine.StartIndex));
                string beforeCaret = _text.Substring(currentLine.StartIndex, caretOffset);
                // 使用 StringFormat 提高测量精度
                var format = new StringFormat(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                currentX = g.MeasureString(beforeCaret, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
            }
            
            // 计算相对于当前行起始位置的 X 偏移
            float relativeX = currentX;
            
            // 在目标行找到对应的位置
            var targetLine = _lines[targetLineIndex];
            int newPosition = FindPositionAtX(targetLine, (int)relativeX);
            
            // 确保新位置在目标行的有效范围内
            newPosition = Math.Max(targetLine.StartIndex, Math.Min(targetLine.EndIndex, newPosition));
            
            if (extendSelection)
            {
                if (_selectionLength == 0)
                {
                    _selectionStart = _caretPosition;
                }
                
                if (newPosition < _selectionStart)
                {
                    _selectionLength = _selectionStart - newPosition;
                    _selectionStart = newPosition;
                }
                else
                {
                    _selectionLength = newPosition - _selectionStart;
                }
            }
            else
            {
                _selectionStart = newPosition;
                _selectionLength = 0;
            }
            
            _caretPosition = newPosition;
            _caretVisible = true;
            
            // 强制刷新显示
            Invalidate();
            Update(); // 立即刷新，确保光标位置更新可见
        }
    }

    private int FindPositionAtX(LineInfo line, int targetX)
    {
        using (var g = CreateGraphics())
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            
            // 如果目标X在行开始之前，返回行开始位置
            if (targetX < 0)
            {
                return line.StartIndex;
            }
            
            // 如果使用富文本，需要按 Run 计算位置
            if (_content != null && _content.Runs.Count > 0)
            {
                return FindPositionAtXWithRuns(g, line, targetX);
            }
            
            // 普通文本模式 - 使用更精确的测量方法
            return FindPositionAtXPlainText(g, line, targetX);
        }
    }
    
    private int FindPositionAtXWithRuns(Graphics g, LineInfo line, int targetX)
    {
        float x = 0;
        int textIndex = line.StartIndex;
        int currentRunStart = 0;
        
        // 找到这一行开始位置对应的 run
        int runIndex = 0;
        for (int i = 0; i < _content!.Runs.Count; i++)
        {
            if (currentRunStart + _content.Runs[i].Text.Length > line.StartIndex)
            {
                runIndex = i;
                break;
            }
            currentRunStart += _content.Runs[i].Text.Length;
        }
        
        // 计算当前 run 在文本中的起始位置
        int runTextStart = 0;
        for (int i = 0; i < runIndex; i++)
        {
            runTextStart += _content.Runs[i].Text.Length;
        }
        
        // 在行内找到字符位置
        while (runIndex < _content.Runs.Count && textIndex < line.EndIndex)
        {
            var run = _content.Runs[runIndex];
            int runStart = runTextStart;
            int runEnd = runTextStart + run.Text.Length;
            
            // 计算这个 run 在当前行中需要显示的部分
            int displayStart = Math.Max(line.StartIndex, runStart);
            // 如果 line.EndIndex 指向换行符，需要排除它
            int lineEndExcludingNewline = line.EndIndex;
            if (lineEndExcludingNewline > line.StartIndex && 
                lineEndExcludingNewline <= _text.Length && 
                _text[lineEndExcludingNewline - 1] == '\n')
            {
                lineEndExcludingNewline = lineEndExcludingNewline - 1;
            }
            int displayEnd = Math.Min(lineEndExcludingNewline, runEnd);
            
            if (displayStart < displayEnd)
            {
                int runOffset = displayStart - runStart;
                int displayLength = displayEnd - displayStart;
                string displayText = run.Text.Substring(runOffset, displayLength);
                
                var runFont = GetFont(run.FontStyle); // 使用缓存的字体
                
                // 使用 StringFormat 提高测量精度
                var format = new StringFormat(StringFormat.GenericTypographic);
                format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                
                // 使用累积宽度测量，更准确
                float runStartX = x;
                
                // 逐字符检查，但使用累积宽度
                for (int i = 0; i < displayText.Length; i++)
                {
                    // 测量从 run 开始到当前字符的宽度
                    string textToChar = displayText.Substring(0, i + 1);
                    float widthToChar = g.MeasureString(textToChar, runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                    
                    // 测量到当前字符之前的宽度
                    float widthBeforeChar = i > 0 ? g.MeasureString(displayText.Substring(0, i), runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width : 0;
                    
                    // 当前字符的宽度
                    float charWidth = widthToChar - widthBeforeChar;
                    
                    // 当前字符的中点位置
                    float charMidPoint = runStartX + widthBeforeChar + charWidth / 2;
                    
                    if (targetX < charMidPoint)
                    {
                        // 不需要 Dispose，因为使用的是缓存的字体
                        return displayStart + i;
                    }
                    
                    x = runStartX + widthToChar;
                }
                
                // 不需要 Dispose，因为使用的是缓存的字体
            }
            
            textIndex = runEnd;
            runTextStart = runEnd;
            runIndex++;
        }
        
        return Math.Min(line.EndIndex, _text.Length);
    }

    private void MoveCaretToLineStart(bool extendSelection)
    {
        EnsureLinesCalculated();
        int lineStart = GetCurrentLineStart();
        MoveCaretToPosition(lineStart, extendSelection);
    }

    private void MoveCaretToLineEnd(bool extendSelection)
    {
        EnsureLinesCalculated();
        int lineEnd = GetCurrentLineEnd();
        MoveCaretToPosition(lineEnd, extendSelection);
    }

    private int GetCurrentLineStart()
    {
        EnsureLinesCalculated();
        
        if (_lines.Count == 0) return 0;
        
        // 确保光标位置有效
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        
        foreach (var line in _lines)
        {
            if (_caretPosition >= line.StartIndex && _caretPosition <= line.EndIndex)
            {
                return line.StartIndex;
            }
        }
        
        // 如果找不到，返回最接近的行开始
        if (_caretPosition < _lines[0].StartIndex)
            return 0;
        if (_caretPosition >= _lines[_lines.Count - 1].EndIndex)
            return _lines[_lines.Count - 1].StartIndex;
        
        return 0;
    }

    private int GetCurrentLineEnd()
    {
        EnsureLinesCalculated();
        
        if (_lines.Count == 0) return _text.Length;
        
        // 确保光标位置有效
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        
        foreach (var line in _lines)
        {
            if (_caretPosition >= line.StartIndex && _caretPosition <= line.EndIndex)
            {
                return line.EndIndex;
            }
        }
        
        // 如果找不到，返回最接近的行结束
        if (_caretPosition < _lines[0].StartIndex)
            return _lines[0].EndIndex;
        if (_caretPosition >= _lines[_lines.Count - 1].EndIndex)
            return _text.Length;
        
        return _text.Length;
    }

    private void MoveCaretToPosition(int position, bool extendSelection)
    {
        // 确保位置有效
        position = Math.Max(0, Math.Min(_text.Length, position));
        
        if (extendSelection)
        {
            if (_selectionLength == 0)
            {
                _selectionStart = _caretPosition;
            }
            
            if (position < _selectionStart)
            {
                _selectionLength = _selectionStart - position;
                _selectionStart = position;
            }
            else
            {
                _selectionLength = position - _selectionStart;
            }
        }
        else
        {
            _selectionStart = position;
            _selectionLength = 0;
        }
        
        _caretPosition = position;
        _caretVisible = true;
        
        // 强制刷新显示
        Invalidate();
        Update(); // 立即刷新，确保光标位置更新可见
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _caretVisible = true;
        _caretPosition = Math.Max(0, Math.Min(_text.Length, _caretPosition));
        Invalidate();
    }
    
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        _caretVisible = true;
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _caretVisible = false;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _linesDirty = true;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _font?.Dispose();
            // 释放字体缓存
            foreach (var cachedFont in _fontCache.Values)
            {
                cachedFont.Dispose();
            }
            _fontCache.Clear();
            _caretTimer?.Dispose();
        }
        base.Dispose(disposing);
    }

    private class LineInfo
    {
        public int StartIndex;
        public int EndIndex;
        public int Y;
    }
}

public class SimpleRichString
{
    public string FontFamily;
    public float FontSize;
    public Color FontColor;
    public FontStyle FontStyle;
    public Color BackgroundColor;
    internal List<Run> Runs;

    public SimpleRichString(string fontFamily, float fontSize)
    {
        this.FontFamily = fontFamily;
        this.FontSize = fontSize;
        this.Runs = new List<Run>();
        // 初始化默认格式
        this.FontColor = Color.Black;
        this.FontStyle = FontStyle.Regular;
        this.BackgroundColor = Color.Transparent;
    }

    public SimpleRichString Append(string text, Color? textColor = null,
        Color? backgroundColor = null, FontStyle fontStyle = FontStyle.Regular)
    {
            
        this.Runs.Add(new Run(text, fontStyle)
        {
            TextColor = textColor,
            BackgroundColor = backgroundColor
        });
        return this;
    }

    /// <summary>Concatenated run text for measurement and search.</summary>
    public string PlainText
    {
        get
        {
            if (Runs.Count == 0)
                return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (Run run in Runs)
                sb.Append(run.Text);
            return sb.ToString();
        }
    }
    public class Run
    {
        public string Text;
        public FontStyle FontStyle;
        public Color? TextColor;
        public Color? BackgroundColor;

        public Run(string text, FontStyle fontStyle)
        {
            this.Text = text;
            this.FontStyle = fontStyle;
        }
    }
}

