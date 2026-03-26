namespace Griddy.Spreadsheet.Undo;

/// <summary>
/// Represents an edit that can be executed and later undone.
/// </summary>
public interface IUndoableCommand
{
    /// <summary>
    /// A human-friendly name used for UI (e.g. menu items like "Undo Set Value").
    /// </summary>
    string PresentationName { get; }

    /// <summary>
    /// Applies the edit.
    /// </summary>
    void Execute();

    /// <summary>
    /// Reverts the edit.
    /// </summary>
    void Undo();
}

