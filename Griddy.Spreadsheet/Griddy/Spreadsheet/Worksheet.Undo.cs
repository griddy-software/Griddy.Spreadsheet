namespace Griddy.Spreadsheet;

partial class Worksheet
{
    internal void ExecuteCommand(global::Griddy.Spreadsheet.Undo.IUndoableCommand command)
    {
        command.Execute();
        UndoManager.Add(command);
    }

    internal void BeginUndoGroup(string presentationName) => UndoManager.BeginGroup(presentationName);

    internal void EndUndoGroup() => UndoManager.EndGroup();
}