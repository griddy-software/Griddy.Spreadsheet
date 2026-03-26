using System.Text;

namespace Griddy.Forms;

partial class SimpleRichTextBox
{
    // ========== 撤销/重做功能 ==========
    
    public void Undo()
    {
        if (_undoRedoManager != null && _undoRedoManager.CanUndo)
        {
            _undoRedoManager.Undo();
        }
    }
    
    public void Redo()
    {
        if (_undoRedoManager != null && _undoRedoManager.CanRedo)
        {
            _undoRedoManager.Redo();
        }
    }
    
    internal void UndoInsertText(int position, int length, int oldSelectionStart, int oldSelectionLength)
    {
        _isUndoRedoOperation = true;
        try
        {
            if (_content != null && _content.Runs.Count > 0)
            {
                // 直接调用私有方法，因为这是同一个 partial class
                for (int i = 0; i < length; i++)
                {
                    DoDeleteCharacterAt(position);
                }
            }
            else
            {
                _text = _text.Remove(position, length);
            }
            
            _caretPosition = position;
            _selectionStart = oldSelectionStart;
            _selectionLength = oldSelectionLength;
            _linesDirty = true;
            Invalidate();
        }
        finally
        {
            _isUndoRedoOperation = false;
        }
    }
    
    internal void UndoDeleteText(int position, string deletedText, SimpleRichString? deletedContent)
    {
        _isUndoRedoOperation = true;
        try
        {
            _caretPosition = position;
            if (deletedContent != null)
            {
                InsertTextWithFormat(deletedText);
            }
            else
            {
                _text = _text.Insert(position, deletedText);
                _caretPosition += deletedText.Length;
            }
            _linesDirty = true;
            Invalidate();
        }
        finally
        {
            _isUndoRedoOperation = false;
        }
    }
    
    private SimpleRichString CloneContent(SimpleRichString source)
    {
        var clone = new SimpleRichString(source.FontFamily, source.FontSize)
        {
            FontColor = source.FontColor,
            FontStyle = source.FontStyle,
            BackgroundColor = source.BackgroundColor
        };
        foreach (var run in source.Runs)
        {
            clone.Runs.Add(new SimpleRichString.Run(run.Text, run.FontStyle)
            {
                TextColor = run.TextColor,
                BackgroundColor = run.BackgroundColor
            });
        }
        return clone;
    }
    
    // ========== 查找和替换功能 ==========
    
    public void Find(string searchText, bool matchCase = false)
    {
        _searchText = searchText;
        _searchMatches.Clear();
        _currentMatchIndex = -1;
        
        if (string.IsNullOrEmpty(searchText) || string.IsNullOrEmpty(_text))
        {
            Invalidate();
            return;
        }
        
        string textToSearch = matchCase ? _text : _text.ToLower();
        string searchLower = matchCase ? searchText : searchText.ToLower();
        
        int index = 0;
        while ((index = textToSearch.IndexOf(searchLower, index)) >= 0)
        {
            _searchMatches.Add(index);
            index += searchText.Length;
        }
        
        if (_searchMatches.Count > 0)
        {
            _currentMatchIndex = 0;
            SelectMatch(_currentMatchIndex);
        }
        
        Invalidate();
    }
    
    public void FindNext()
    {
        if (_searchMatches.Count == 0) return;
        
        _currentMatchIndex = (_currentMatchIndex + 1) % _searchMatches.Count;
        SelectMatch(_currentMatchIndex);
    }
    
    public void FindPrevious()
    {
        if (_searchMatches.Count == 0) return;
        
        _currentMatchIndex = (_currentMatchIndex - 1 + _searchMatches.Count) % _searchMatches.Count;
        SelectMatch(_currentMatchIndex);
    }
    
    public void Replace(string searchText, string replaceText, bool replaceAll = false)
    {
        if (string.IsNullOrEmpty(searchText)) return;
        
        if (replaceAll)
        {
            // 替换所有匹配项
            int count = 0;
            int index = 0;
            while ((index = _text.IndexOf(searchText, index)) >= 0)
            {
                _text = _text.Remove(index, searchText.Length);
                _text = _text.Insert(index, replaceText);
                index += replaceText.Length;
                count++;
            }
            
            if (count > 0)
            {
                _linesDirty = true;
                Invalidate();
            }
        }
        else
        {
            // 替换当前选择
            if (_selectionLength > 0)
            {
                string selectedText = _text.Substring(_selectionStart, _selectionLength);
                if (selectedText == searchText)
                {
                    _text = _text.Remove(_selectionStart, _selectionLength);
                    _text = _text.Insert(_selectionStart, replaceText);
                    _caretPosition = _selectionStart + replaceText.Length;
                    _selectionLength = 0;
                    _linesDirty = true;
                    Invalidate();
                }
            }
        }
    }
    
    private void SelectMatch(int matchIndex)
    {
        if (matchIndex >= 0 && matchIndex < _searchMatches.Count)
        {
            _selectionStart = _searchMatches[matchIndex];
            _selectionLength = _searchText.Length;
            _caretPosition = _selectionStart + _selectionLength;
            ScrollToSelection();
            Invalidate();
        }
    }
    
    private void ScrollToSelection()
    {
        // 简单的滚动实现，确保选择区域可见
        // 可以后续增强为自动滚动
    }
    
    private void ShowFindDialog()
    {
        // 简单的查找对话框
        using var dialog = new Form
        {
            Text = "查找",
            Size = new Size(300, 120),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        
        var txtSearch = new TextBox { Location = new Point(10, 10), Width = 270, Text = _searchText };
        var btnFind = new Button { Text = "查找下一个", Location = new Point(10, 40), Width = 80 };
        var btnCancel = new Button { Text = "取消", Location = new Point(200, 40), Width = 80 };
        
        btnFind.Click += (s, e) =>
        {
            Find(txtSearch.Text);
            if (_searchMatches.Count > 0)
            {
                FindNext();
            }
        };
        
        btnCancel.Click += (s, e) => dialog.Close();
        
        dialog.Controls.AddRange(new Control[] { txtSearch, btnFind, btnCancel });
        dialog.ShowDialog(this);
    }
    
    private void ShowFindReplaceDialog()
    {
        // 简单的查找替换对话框
        using var dialog = new Form
        {
            Text = "查找和替换",
            Size = new Size(350, 150),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false
        };
        
        var lblFind = new Label { Text = "查找:", Location = new Point(10, 10), Width = 50 };
        var txtFind = new TextBox { Location = new Point(70, 10), Width = 260, Text = _searchText };
        var lblReplace = new Label { Text = "替换:", Location = new Point(10, 40), Width = 50 };
        var txtReplace = new TextBox { Location = new Point(70, 40), Width = 260 };
        
        var btnFind = new Button { Text = "查找", Location = new Point(10, 70), Width = 70 };
        var btnReplace = new Button { Text = "替换", Location = new Point(90, 70), Width = 70 };
        var btnReplaceAll = new Button { Text = "全部替换", Location = new Point(170, 70), Width = 80 };
        var btnCancel = new Button { Text = "取消", Location = new Point(260, 70), Width = 70 };
        
        btnFind.Click += (s, e) => Find(txtFind.Text);
        btnReplace.Click += (s, e) => Replace(txtFind.Text, txtReplace.Text, false);
        btnReplaceAll.Click += (s, e) => Replace(txtFind.Text, txtReplace.Text, true);
        btnCancel.Click += (s, e) => dialog.Close();
        
        dialog.Controls.AddRange(new Control[] { lblFind, txtFind, lblReplace, txtReplace, btnFind, btnReplace, btnReplaceAll, btnCancel });
        dialog.ShowDialog(this);
    }
    
    // ========== 格式复制/粘贴功能 ==========
    
    public void CopyFormat()
    {
        if (_selectionLength > 0 && _content != null)
        {
            // 获取选择区域第一个字符的格式
            int textIndex = 0;
            foreach (var run in _content.Runs)
            {
                if (_selectionStart >= textIndex && _selectionStart < textIndex + run.Text.Length)
                {
                    _copiedFormat = new RunFormat(run);
                    return;
                }
                textIndex += run.Text.Length;
            }
        }
        else if (_content != null && _content.Runs.Count > 0)
        {
            // 获取光标位置字符的格式
            int textIndex = 0;
            foreach (var run in _content.Runs)
            {
                if (_caretPosition >= textIndex && _caretPosition <= textIndex + run.Text.Length)
                {
                    _copiedFormat = new RunFormat(run);
                    return;
                }
                textIndex += run.Text.Length;
            }
        }
    }
    
    public void PasteFormat()
    {
        if (_copiedFormat == null || _content == null) return;
        
        if (_selectionLength > 0)
        {
            // 应用格式到选择区域
            ApplyFormatToSelection(_copiedFormat);
        }
        else
        {
            // 应用格式到光标位置
            ApplyFormatToCaret(_copiedFormat);
        }
        
        Invalidate();
    }
    
    private void ApplyFormatToSelection(RunFormat format)
    {
        if (_content == null) return;
        
        int selectionEnd = _selectionStart + _selectionLength;
        int textIndex = 0;
        
        for (int i = 0; i < _content.Runs.Count; i++)
        {
            var run = _content.Runs[i];
            int runStart = textIndex;
            int runEnd = textIndex + run.Text.Length;
            
            if (runEnd <= _selectionStart)
            {
                textIndex = runEnd;
                continue;
            }
            
            if (runStart >= selectionEnd)
            {
                break;
            }
            
            // 应用格式
            format.ApplyTo(run);
            
            textIndex = runEnd;
        }
    }
    
    private void ApplyFormatToCaret(RunFormat format)
    {
        if (_content == null) return;
        
        int textIndex = 0;
        foreach (var run in _content.Runs)
        {
            if (_caretPosition >= textIndex && _caretPosition <= textIndex + run.Text.Length)
            {
                format.ApplyTo(run);
                return;
            }
            textIndex += run.Text.Length;
        }
    }
    
    // ========== 段落对齐功能 ==========
    
    private void DrawTextWithAlignment(Graphics g)
    {
        if (_content != null && _content.Runs.Count > 0)
        {
            DrawRichTextWithAlignment(g);
        }
        else
        {
            DrawPlainTextWithAlignment(g);
        }
    }
    
    private void DrawPlainTextWithAlignment(Graphics g)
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
                
                if (lineText.Length > 0)
                {
                    float x = CalculateLineX(line, lineText, g);
                    g.DrawString(lineText, _font, new SolidBrush(ForeColor), x, line.Y, format);
                }
            }
        }
    }
    
    private void DrawRichTextWithAlignment(Graphics g)
    {
        if (_content == null) return;
        
        foreach (var line in _lines)
        {
            // 空行（StartIndex == EndIndex）不绘制
            if (line.StartIndex >= _text.Length || line.StartIndex == line.EndIndex) continue;
            
            int textIndex = 0;
            
            // 计算行文本宽度（排除换行符）
            string lineText = _text.Substring(line.StartIndex, Math.Min(line.EndIndex - line.StartIndex, _text.Length - line.StartIndex));
            if (lineText.EndsWith("\n"))
            {
                lineText = lineText.Substring(0, lineText.Length - 1);
            }
            
            // 如果空行，跳过绘制
            if (string.IsNullOrEmpty(lineText))
            {
                continue;
            }
            
            // 计算这一行的起始 X 位置（根据对齐方式）
            float lineStartX = CalculateLineX(line, lineText, g);
            float x = lineStartX; // 从对齐后的起始位置开始绘制
            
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
                    
                    var textColor = run.TextColor ?? ForeColor;
                    var runFont = GetFont(run.FontStyle); // 使用缓存的字体
                    // 使用 StringFormat 提高测量精度，与测量保持一致
                    var format = new StringFormat(StringFormat.GenericTypographic);
                    format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                    
                    // 先测量文本宽度（排除换行符后的文本）
                    float textWidth = g.MeasureString(displayText, runFont, new SizeF(float.MaxValue, float.MaxValue), format).Width;
                    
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
    
    private float CalculateLineX(LineInfo line, string lineText, Graphics g)
    {
        // 使用 StringFormat 提高测量精度，与绘制保持一致
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        float lineWidth = g.MeasureString(lineText, _font, new SizeF(float.MaxValue, float.MaxValue), format).Width;
        int availableWidth = Width - _padding * 2;
        
        return _alignment switch
        {
            ParagraphAlignment.Left => _padding,
            ParagraphAlignment.Center => _padding + (availableWidth - lineWidth) / 2,
            ParagraphAlignment.Right => _padding + availableWidth - lineWidth,
            ParagraphAlignment.Justify => _padding, // 两端对齐需要更复杂的实现
            _ => _padding
        };
    }
}

