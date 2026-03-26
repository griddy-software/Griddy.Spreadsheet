namespace Griddy.Forms;

/// <summary>
/// 撤销/重做管理器
/// </summary>
public class UndoRedoManager
{
    private readonly Stack<IUndoableCommand> _undoStack = new();
    private readonly Stack<IUndoableCommand> _redoStack = new();
    private const int MaxHistorySize = 100;

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    public void Execute(IUndoableCommand command)
    {
        command.Execute();
        _undoStack.Push(command);
        
        // 限制历史记录大小
        if (_undoStack.Count > MaxHistorySize)
        {
            var oldStack = new Stack<IUndoableCommand>();
            while (_undoStack.Count > MaxHistorySize - 1)
            {
                oldStack.Push(_undoStack.Pop());
            }
            _undoStack.Clear();
            while (oldStack.Count > 0)
            {
                _undoStack.Push(oldStack.Pop());
            }
        }
        
        _redoStack.Clear();
    }

    public void Undo()
    {
        if (_undoStack.Count > 0)
        {
            var command = _undoStack.Pop();
            command.Undo();
            _redoStack.Push(command);
        }
    }

    public void Redo()
    {
        if (_redoStack.Count > 0)
        {
            var command = _redoStack.Pop();
            command.Execute();
            _undoStack.Push(command);
        }
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
    }
}

/// <summary>
/// 可撤销的命令接口
/// </summary>
public interface IUndoableCommand
{
    void Execute();
    void Undo();
}

/// <summary>
/// 文本插入命令
/// </summary>
public class InsertTextCommand : IUndoableCommand
{
    private readonly SimpleRichTextBox _textBox;
    private readonly string _text;
    private readonly int _position;
    private readonly int _selectionStart;
    private readonly int _selectionLength;

    public InsertTextCommand(SimpleRichTextBox textBox, string text, int position, int selectionStart, int selectionLength)
    {
        _textBox = textBox;
        _text = text;
        _position = position;
        _selectionStart = selectionStart;
        _selectionLength = selectionLength;
    }

    public void Execute()
    {
        // 执行插入操作（由 SimpleRichTextBox 内部处理）
    }

    public void Undo()
    {
        _textBox.UndoInsertText(_position, _text.Length, _selectionStart, _selectionLength);
    }
}

/// <summary>
/// 文本删除命令
/// </summary>
public class DeleteTextCommand : IUndoableCommand
{
    private readonly SimpleRichTextBox _textBox;
    private readonly string _deletedText;
    private readonly int _position;
    private readonly SimpleRichString? _deletedContent;

    public DeleteTextCommand(SimpleRichTextBox textBox, string deletedText, int position, SimpleRichString? deletedContent = null)
    {
        _textBox = textBox;
        _deletedText = deletedText;
        _position = position;
        _deletedContent = deletedContent;
    }

    public void Execute()
    {
        // 执行删除操作（由 SimpleRichTextBox 内部处理）
    }

    public void Undo()
    {
        _textBox.UndoDeleteText(_position, _deletedText, _deletedContent);
    }
}

