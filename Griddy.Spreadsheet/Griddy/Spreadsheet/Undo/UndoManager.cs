using System.Collections.Generic;
using System.Linq;
using System;

namespace Griddy.Spreadsheet.Undo;

/// <summary>
/// Manages undo/redo history for a sequence of <see cref="IUndoableCommand"/>.
/// </summary>
public sealed class UndoManager
{
    private readonly Stack<IUndoableCommand> _undoStack = new();
    private readonly Stack<IUndoableCommand> _redoStack = new();

    private CompoundCommand? _openGroup;

    /// <summary>
    /// Raised when the undo/redo state changes (e.g. after Add/Undo/Redo/Clear).
    /// Subscribe to refresh UI enable/disable states.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Maximum number of undo items to keep. Set to 0 or negative to keep unlimited.
    /// </summary>
    public int Limit { get; set; } = 500;

    /// <summary>
    /// True when there is at least one command that can be undone.
    /// </summary>
    public bool CanUndo => _undoStack.Count > 0 || (_openGroup?.HasAnyEdits ?? false);

    /// <summary>
    /// True when there is at least one command that can be redone.
    /// </summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>
    /// The presentation name of the next command that would be undone.
    /// </summary>
    public string? UndoPresentationName => _undoStack.Count > 0 ? _undoStack.Peek().PresentationName : null;

    /// <summary>
    /// The presentation name of the next command that would be redone.
    /// </summary>
    public string? RedoPresentationName => _redoStack.Count > 0 ? _redoStack.Peek().PresentationName : null;

    /// <summary>
    /// Adds an already-executed command to the undo history.
    /// This will clear the redo stack.
    /// </summary>
    public void Add(IUndoableCommand command)
    {
        if (_openGroup is not null)
        {
            _openGroup.Add(command);
            return;
        }

        PushUndo(command);
        _redoStack.Clear();
        OnStateChanged();
    }

    /// <summary>
    /// Starts a compound undo group; commands added while the group is open will be undone/redone as one unit.
    /// </summary>
    public void BeginGroup(string presentationName)
    {
        if (_openGroup is not null)
            throw new InvalidOperationException("Undo group already open.");
        _openGroup = new CompoundCommand(presentationName);
        OnStateChanged();
    }

    /// <summary>
    /// Ends the current undo group (if any) and pushes it as a single undo item.
    /// </summary>
    public void EndGroup()
    {
        if (_openGroup is null)
            return;

        var group = _openGroup;
        _openGroup = null;

        if (!group.HasAnyEdits)
        {
            OnStateChanged();
            return;
        }

        PushUndo(group);
        _redoStack.Clear();
        OnStateChanged();
    }

    /// <summary>
    /// Undoes the latest command.
    /// </summary>
    public void Undo()
    {
        if (_openGroup is not null)
            throw new InvalidOperationException("Cannot Undo while an undo group is open.");
        if (_undoStack.Count == 0)
            return;

        var cmd = _undoStack.Pop();
        cmd.Undo();
        _redoStack.Push(cmd);
        OnStateChanged();
    }

    /// <summary>
    /// Redoes the latest undone command.
    /// </summary>
    public void Redo()
    {
        if (_openGroup is not null)
            throw new InvalidOperationException("Cannot Redo while an undo group is open.");
        if (_redoStack.Count == 0)
            return;

        var cmd = _redoStack.Pop();
        cmd.Execute();
        _undoStack.Push(cmd);
        OnStateChanged();
    }

    /// <summary>
    /// Clears undo/redo history.
    /// </summary>
    public void DiscardAllEdits()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        _openGroup = null;
        OnStateChanged();
    }

    private void PushUndo(IUndoableCommand command)
    {
        _undoStack.Push(command);
        EnforceLimit();
    }

    private void EnforceLimit()
    {
        if (Limit <= 0)
            return;
        if (_undoStack.Count <= Limit)
            return;

        // Stack<T> has no TrimToSize-by-removal; rebuild keeping most recent.
        var keep = _undoStack.Take(Limit).Reverse().ToArray(); // keep newest Limit
        _undoStack.Clear();
        foreach (var cmd in keep)
            _undoStack.Push(cmd);
    }

    private sealed class CompoundCommand(string presentationName) : IUndoableCommand
    {
        private readonly List<IUndoableCommand> _commands = new();

        public string PresentationName { get; } = presentationName;
        public bool HasAnyEdits => _commands.Count > 0;

        public void Add(IUndoableCommand cmd) => _commands.Add(cmd);

        public void Execute()
        {
            foreach (var cmd in _commands)
                cmd.Execute();
        }

        public void Undo()
        {
            for (int i = _commands.Count - 1; i >= 0; i--)
                _commands[i].Undo();
        }
    }

    private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}

