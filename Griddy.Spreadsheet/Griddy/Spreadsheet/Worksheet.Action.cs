using System.Reflection;
namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    // public class CommandCode
    // {
    //     public static readonly CommandCode Cut = new CommandCode(Keys.Control | Keys.X);
    //     public static readonly CommandCode Copy = new CommandCode(Keys.Control | Keys.C);
    //     public static readonly CommandCode Paste = new CommandCode(Keys.Control | Keys.V);
    //     public static readonly CommandCode Undo = new CommandCode(Keys.Control | Keys.Z);
    //     public static readonly CommandCode Redo = new CommandCode(Keys.Control | Keys.Y);
    //     public static readonly CommandCode SelectAll = new CommandCode(Keys.ControlKey | Keys.A);
    //     public static readonly CommandCode Delete = new CommandCode(Keys.Delete);
    //     public static readonly CommandCode InsertRow = new CommandCode(Keys.Control | Keys.Shift | Keys.I);
    //     public static readonly CommandCode InsertColumn = new CommandCode(Keys.Control | Keys.I);
    //     public static readonly CommandCode DeleteRow = new CommandCode(Keys.Control | Keys.Shift);
    //     public static readonly CommandCode DeleteColumn = new CommandCode(Keys.Control | Keys.D);
    //
    //
    //     #region Move
    //
    //     public static readonly CommandCode MoveLeft = new CommandCode(Keys.Left);
    //     public static readonly CommandCode MoveRight = new CommandCode(Keys.Right);
    //     public static readonly CommandCode MoveUp = new CommandCode(Keys.Up);
    //     public static readonly CommandCode MoveDown = new CommandCode(Keys.Down);
    //
    //     public static readonly CommandCode MoveLeft1 = new CommandCode(Keys.Shift | Keys.Tab);
    //     public static readonly CommandCode MoveRight1 = new CommandCode(Keys.Tab);
    //
    //     public static readonly CommandCode MovePageUp = new CommandCode(Keys.PageUp);
    //     public static readonly CommandCode MovePageDown = new CommandCode(Keys.PageDown);
    //     public static readonly CommandCode MovePageLeft = new CommandCode(Keys.Alt | Keys.PageUp);
    //     public static readonly CommandCode MovePageRight = new CommandCode(Keys.Alt | Keys.PageDown);
    //
    //     public static readonly CommandCode MoveHome = new CommandCode(Keys.Control | Keys.Up);
    //     public static readonly CommandCode MoveEnd = new CommandCode(Keys.Control | Keys.Down);
    //
    //
    //     //移到最左边的单元格
    //     public static readonly CommandCode MoveLeftEnd = new CommandCode(Keys.Control | Keys.Left);
    //
    //     //移到最右边的单元格
    //     public static readonly CommandCode MoveRightEnd = new CommandCode(Keys.Control | Keys.Right);
    //
    //     #endregion
    //
    //     public static readonly CommandCode Merge = new CommandCode(Keys.Control | Keys.M);
    //
    //     public static readonly CommandCode Format = new CommandCode(Keys.Control | Keys.F);
    //     public static readonly CommandCode FormatBold = new CommandCode(Keys.Control | Keys.B);
    //     public static readonly CommandCode FormatItalic = new CommandCode(Keys.Control | Keys.I);
    //     public static readonly CommandCode FormatUnderline = new CommandCode(Keys.Control | Keys.U);
    //     public static readonly CommandCode FormatStrikeout = new CommandCode(Keys.Control | Keys.T);
    //     public static readonly CommandCode FormatAlignLeft = new CommandCode(Keys.Control | Keys.L);
    //     public static readonly CommandCode FormatAlignCenter = new CommandCode(Keys.Control | Keys.E);
    //     public static readonly CommandCode FormatAlignRight = new CommandCode(Keys.Control | Keys.R);
    //
    //     public static readonly CommandCode FormatAlignTop = new CommandCode(Keys.Control | Keys.T);
    //
    //     //输入日期
    //     public static readonly CommandCode EnterDate = new CommandCode(Keys.Control | Keys.OemSemicolon);
    //     public static readonly CommandCode EnterTime = new CommandCode(Keys.Control | Keys.ShiftKey);
    //
    //
    //     public static readonly CommandCode ZoomIn = new CommandCode(Keys.Control | Keys.Oemplus);
    //     public static readonly CommandCode ZoomOut = new CommandCode(Keys.Control | Keys.OemMinus);
    //     public static readonly CommandCode ZoomReset = new CommandCode(Keys.Control | Keys.D0);
    //     public Keys Keys { get; private set; }
    //
    //     public CommandCode(Keys keys)
    //     {
    //         Keys = keys;
    //     }
    // }
    //
    // internal class CommandContext
    // {
    //     //public IWorksheet Worksheet = null!;
    //     //public object? Data = null;
    //
    //     //public CommandContext(IWorksheet worksheet)
    //     //{
    //     //    this.Worksheet = worksheet;
    //     //}
    //
    //     //public CommandContext(Worksheet worksheet, object? data) : this(worksheet)
    //     //{
    //     //    Data = data;
    //     //}
    //
    //     public List<string>? Arguments { get; internal set; }
    //     public string Result { get; internal set; } = string.Empty;
    // }
    //
    // internal class Command
    // {
    //     private CommandCode commandCode;
    //     private MethodInfo methodInfo;
    //
    //     public Command(CommandCode commandCode, MethodInfo methodInfo)
    //     {
    //         this.commandCode = commandCode;
    //         this.methodInfo = methodInfo;
    //     }
    //
    //     public void Execute(IWorksheet worksheet)
    //     {
    //         object[] parameters = { new CommandContext() };
    //
    //         methodInfo.Invoke(worksheet, parameters);
    //     }
    //
    //     public void Execute(object obj)
    //     {
    //         object[] parameters = { new CommandContext() };
    //         methodInfo.Invoke(obj, parameters);
    //     }
    // }
    //
    // internal class CommandManager
    // {
    //     //private static Dictionary<CommandCode, Command> commands = [];
    //     private static Dictionary<Keys, Command> KeyCommands = [];
    //     public static int Count => KeyCommands.Count;
    //
    //     public static void Register(CommandCode commandCode, MethodInfo methodInfo)
    //     {
    //         if (KeyCommands.ContainsKey(commandCode.Keys))
    //         {
    //             //throw new ArgumentException("Command already registered");
    //             return;
    //         }
    //
    //         KeyCommands.Add(commandCode.Keys, new Command(commandCode, methodInfo));
    //     }
    //
    //     public static void Unregister(CommandCode commandCode)
    //     {
    //         KeyCommands.Remove(commandCode.Keys);
    //     }
    //
    //     public static Command? GetCommand(CommandCode commandCode)
    //     {
    //         if (KeyCommands.TryGetValue(commandCode.Keys, out Command? command))
    //         {
    //             return command;
    //         }
    //
    //         return null;
    //     }
    //
    //     public static Command? GetCommand(string name)
    //     {
    //         throw new NotImplementedException();
    //     }
    //
    //     public static Command? GetCommand(Keys keys)
    //     {
    //         if (KeyCommands.TryGetValue(keys, out Command? command))
    //         {
    //             return command;
    //         }
    //
    //         return null;
    //     }
    // }
    //
    // internal static bool commandsInitialized = false;
    //
    // internal void InitCommands()
    // {
    //     if (!commandsInitialized)
    //     {
    //         commandsInitialized = true;
    //         Type[] parameterTypes = { typeof(CommandContext) };
    //
    //         CommandManager.Register(CommandCode.Cut,
    //             typeof(Worksheet).GetMethod("Cut", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.Copy,
    //             typeof(Worksheet).GetMethod("Copy", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.Paste,
    //             typeof(Worksheet).GetMethod("Paste", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.SelectAll,
    //             typeof(Worksheet).GetMethod("SelectAll", BindingFlags.NonPublic | BindingFlags.Instance,
    //                 parameterTypes));
    //         CommandManager.Register(CommandCode.Delete,
    //             typeof(Worksheet).GetMethod("Delete", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.Undo,
    //             typeof(Worksheet).GetMethod("Undo", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.Redo,
    //             typeof(Worksheet).GetMethod("Redo", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //
    //         //#region Move
    //
    //         //CommandManager.Register(CommandCode.MoveHome,
    //         //    typeof(Worksheet).GetMethod("MoveHome", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveEnd,
    //         //    typeof(Worksheet).GetMethod("MoveEnd", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //
    //         //CommandManager.Register(CommandCode.MoveRightEnd,
    //         //    typeof(Worksheet).GetMethod("MoveRightEnd", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveLeftEnd,
    //         //    typeof(Worksheet).GetMethod("MoveLeftEnd", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //
    //         //CommandManager.Register(CommandCode.MovePageUp,
    //         //    typeof(Worksheet).GetMethod("MovePageUp", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MovePageDown,
    //         //    typeof(Worksheet).GetMethod("MovePageDown", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MovePageLeft,
    //         //    typeof(Worksheet).GetMethod("MovePageLeft", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MovePageRight,
    //         //    typeof(Worksheet).GetMethod("MovePageRight", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //
    //         //CommandManager.Register(CommandCode.MoveDown,
    //         //    typeof(Worksheet).GetMethod("MoveDown", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveUp,
    //         //    typeof(Worksheet).GetMethod("MoveUp", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveLeft,
    //         //    typeof(Worksheet).GetMethod("MoveLeft", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveRight,
    //         //    typeof(Worksheet).GetMethod("MoveRight", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //
    //
    //         //CommandManager.Register(CommandCode.MoveLeft1,
    //         //    typeof(Worksheet).GetMethod("MoveLeft", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //         //CommandManager.Register(CommandCode.MoveRight1,
    //         //    typeof(Worksheet).GetMethod("MoveRight", BindingFlags.NonPublic | BindingFlags.Instance,
    //         //        parameterTypes));
    //
    //         //#endregion
    //
    //         CommandManager.Register(CommandCode.Merge,
    //             typeof(Worksheet).GetMethod("Merge", BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes));
    //         CommandManager.Register(CommandCode.EnterDate,
    //             typeof(Worksheet).GetMethod("EnterDate", BindingFlags.NonPublic | BindingFlags.Instance,
    //                 parameterTypes));
    //         CommandManager.Register(CommandCode.EnterTime,
    //             typeof(Worksheet).GetMethod("EnterTime", BindingFlags.NonPublic | BindingFlags.Instance,
    //                 parameterTypes));
    //     }
    // }
}