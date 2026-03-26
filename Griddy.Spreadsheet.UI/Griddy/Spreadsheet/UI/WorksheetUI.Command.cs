using System.Reflection;
using Griddy.Spreadsheet.View;

namespace Griddy.Spreadsheet.UI;

partial class WorkseetUI
{
    public class CommandCode
    {
        public static readonly CommandCode Cut = new CommandCode(Keys.Control | Keys.X);
        public static readonly CommandCode Copy = new CommandCode(Keys.Control | Keys.C);
        public static readonly CommandCode Paste = new CommandCode(Keys.Control | Keys.V);
        public static readonly CommandCode Undo = new CommandCode(Keys.Control | Keys.Z);
        public static readonly CommandCode Redo = new CommandCode(Keys.Control | Keys.Y);
        public static readonly CommandCode SelectAll = new CommandCode(Keys.Control | Keys.A);
        public static readonly CommandCode Delete = new CommandCode(Keys.Delete);

        public static readonly CommandCode InsertRow = new CommandCode(Keys.Control | Keys.Shift | Keys.I);
        public static readonly CommandCode InsertColumn = new CommandCode(Keys.Control | Keys.Shift | Keys.Oemplus);
        /// <summary>Excel：Ctrl+D 向下填充（不得挪作删除列等用途）。</summary>
        public static readonly CommandCode FillDown = new CommandCode(Keys.Control | Keys.D);
        /// <summary>Excel：Ctrl+R 向右填充。</summary>
        public static readonly CommandCode FillRight = new CommandCode(Keys.Control | Keys.R);
        /// <summary>Excel：Ctrl+Shift+- 删除行（与“删除单元格”对话框习惯一致）。</summary>
        public static readonly CommandCode DeleteRow = new CommandCode(Keys.Control | Keys.Shift | Keys.OemMinus);
        /// <summary>Excel：Ctrl+- 打开删除对话框；此处保留为删除列命令键位。</summary>
        public static readonly CommandCode DeleteColumn = new CommandCode(Keys.Control | Keys.OemMinus);

        #region Move

        public static readonly CommandCode MoveLeft = new CommandCode(Keys.Left);
        public static readonly CommandCode MoveRight = new CommandCode(Keys.Right);
        public static readonly CommandCode MoveUp = new CommandCode(Keys.Up);
        public static readonly CommandCode MoveDown = new CommandCode(Keys.Down);

        public static readonly CommandCode MoveLeft1 = new CommandCode(Keys.Shift | Keys.Tab);
        public static readonly CommandCode MoveRight1 = new CommandCode(Keys.Tab);
        public static readonly CommandCode MoveDownInSelection = new CommandCode(Keys.Enter);
        public static readonly CommandCode MoveUpInSelection = new CommandCode(Keys.Shift | Keys.Enter);


        public static readonly CommandCode MovePageUp = new CommandCode(Keys.PageUp);
        public static readonly CommandCode MovePageDown = new CommandCode(Keys.PageDown);
        public static readonly CommandCode MovePageLeft = new CommandCode(Keys.Alt | Keys.PageUp);
        public static readonly CommandCode MovePageRight = new CommandCode(Keys.Alt | Keys.PageDown);

        public static readonly CommandCode NavigateWorksheetHome = new CommandCode(Keys.Control | Keys.Home);
        public static readonly CommandCode NavigateWorksheetEnd = new CommandCode(Keys.Control | Keys.End);
        public static readonly CommandCode MoveRegionEdgeUp = new CommandCode(Keys.Control | Keys.Up);
        /// <summary>Excel：Ctrl+↓。</summary>
        public static readonly CommandCode MoveRegionEdgeDown = new CommandCode(Keys.Control | Keys.Down);
        /// <summary>Excel：Ctrl+←。</summary>
        public static readonly CommandCode MoveRegionEdgeLeft = new CommandCode(Keys.Control | Keys.Left);
        /// <summary>Excel：Ctrl+→。</summary>
        public static readonly CommandCode MoveRegionEdgeRight = new CommandCode(Keys.Control | Keys.Right);

        #endregion

        /// <summary>Excel 无默认 Ctrl+M 合并；使用 Ctrl+Shift+M 避免占用。</summary>
        public static readonly CommandCode Merge = new CommandCode(Keys.Control | Keys.Shift | Keys.M);

        /// <summary>Excel：Ctrl+1 设置单元格格式。</summary>
        public static readonly CommandCode FormatCells = new CommandCode(Keys.Control | Keys.D1);
        public static readonly CommandCode Find = new CommandCode(Keys.Control | Keys.F);
        public static readonly CommandCode FormatBold = new CommandCode(Keys.Control | Keys.B);
        public static readonly CommandCode FormatItalic = new CommandCode(Keys.Control | Keys.I);
        public static readonly CommandCode FormatUnderline = new CommandCode(Keys.Control | Keys.U);
        public static readonly CommandCode FormatStrikeout = new CommandCode(Keys.Control | Keys.D5);

        public static readonly CommandCode FlashFill = new CommandCode(Keys.Control | Keys.E);

        public static readonly CommandCode InsertTable = new CommandCode(Keys.Control | Keys.T);

        public static readonly CommandCode EnterDate = new CommandCode(Keys.Control | Keys.OemSemicolon);
        public static readonly CommandCode EnterTime = new CommandCode(Keys.Control | Keys.Shift | Keys.OemSemicolon);
        
        public static readonly CommandCode ZoomIn = new CommandCode(Keys.Control | Keys.Alt | Keys.Oemplus);
        public static readonly CommandCode ZoomOut = new CommandCode(Keys.Control | Keys.Alt | Keys.OemMinus);

        public Keys Keys { get; private set; }

        public CommandCode(Keys keys)
        {
            Keys = keys;
        }
    }
    internal class CommandContext
    {
        //public IWorksheet Worksheet = null!;
        //public object? Data = null;

        //public CommandContext(IWorksheet worksheet)
        //{
        //    this.Worksheet = worksheet;
        //}

        //public CommandContext(Worksheet worksheet, object? data) : this(worksheet)
        //{
        //    Data = data;
        //}

        public List<string>? Arguments { get; internal set; }
        public string Result { get; internal set; } = string.Empty;
    }

    internal class Command
    {
        private CommandCode commandCode;
        private MethodInfo methodInfo;

        public Command(CommandCode commandCode, MethodInfo methodInfo)
        {
            this.commandCode = commandCode;
            this.methodInfo = methodInfo;
        }

        public void Execute(IWorksheet worksheet)
        {
            object[] parameters = { new CommandContext() };

            methodInfo.Invoke(worksheet, parameters);
        }

        public void Execute(object obj)
        {
            object[] parameters = { new CommandContext() };
            methodInfo.Invoke(obj, null);
        }
    }

    internal class CommandManager
    {
        //private static Dictionary<CommandCode, Command> commands = [];
        private static Dictionary<Keys, Command> KeyCommands = [];
        public static int Count => KeyCommands.Count;

        public static void Register(CommandCode commandCode, MethodInfo methodInfo)
        {
            if (KeyCommands.ContainsKey(commandCode.Keys))
            {
                //throw new ArgumentException("Command already registered");
                return;
            }

            KeyCommands.Add(commandCode.Keys, new Command(commandCode, methodInfo));
        }

        public static void Unregister(CommandCode commandCode)
        {
            KeyCommands.Remove(commandCode.Keys);
        }

        public static Command? GetCommand(CommandCode commandCode)
        {
            if (KeyCommands.TryGetValue(commandCode.Keys, out Command? command))
            {
                return command;
            }

            return null;
        }

        public static Command? GetCommand(string name)
        {
            throw new NotImplementedException();
        }

        public static Command? GetCommand(Keys keys)
        {
            if (KeyCommands.TryGetValue(keys, out Command? command))
            {
                return command;
            }

            return null;
        }
    }

    internal static bool commandsInitialized = false;

    internal void InitUICommands()
    {
        if (commandsInitialized)
        {
            return;
        }

        commandsInitialized = true;

        CommandManager.Register(CommandCode.Cut, typeof(WorksheetView).GetMethod("Cut", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Copy, typeof(WorksheetView).GetMethod("Copy", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Paste, typeof(WorksheetView).GetMethod("Paste", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.SelectAll, typeof(WorksheetView).GetMethod("SelectAll", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Delete, typeof(WorksheetView).GetMethod("Delete", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Undo, typeof(WorksheetView).GetMethod("Undo", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Redo, typeof(WorksheetView).GetMethod("Redo", BindingFlags.NonPublic | BindingFlags.Instance));

        #region Move

        CommandManager.Register(CommandCode.NavigateWorksheetHome, typeof(WorksheetView).GetMethod("NavigateWorksheetHome", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.NavigateWorksheetEnd, typeof(WorksheetView).GetMethod("NavigateWorksheetEnd", BindingFlags.NonPublic | BindingFlags.Instance));

        CommandManager.Register(CommandCode.MoveRegionEdgeUp, typeof(WorksheetView).GetMethod("MoveRegionEdgeUp", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveRegionEdgeDown, typeof(WorksheetView).GetMethod("MoveRegionEdgeDown", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveRegionEdgeLeft, typeof(WorksheetView).GetMethod("MoveRegionEdgeLeft", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveRegionEdgeRight, typeof(WorksheetView).GetMethod("MoveRegionEdgeRight", BindingFlags.NonPublic | BindingFlags.Instance));

        CommandManager.Register(CommandCode.MovePageUp, typeof(WorksheetView).GetMethod("MovePageUp", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MovePageDown, typeof(WorksheetView).GetMethod("MovePageDown", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MovePageLeft, typeof(WorksheetView).GetMethod("MovePageLeft", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MovePageRight, typeof(WorksheetView).GetMethod("MovePageRight", BindingFlags.NonPublic | BindingFlags.Instance));

        CommandManager.Register(CommandCode.MoveDown, typeof(WorksheetView).GetMethod("MoveDown", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveUp, typeof(WorksheetView).GetMethod("MoveUp", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveLeft, typeof(WorksheetView).GetMethod("MoveLeft", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveRight, typeof(WorksheetView).GetMethod("MoveRight", BindingFlags.NonPublic | BindingFlags.Instance));


        CommandManager.Register(CommandCode.MoveLeft1, typeof(WorksheetView).GetMethod("MoveLeft", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveRight1, typeof(WorksheetView).GetMethod("MoveRight", BindingFlags.NonPublic | BindingFlags.Instance));

        CommandManager.Register(CommandCode.MoveDownInSelection, typeof(WorksheetView).GetMethod("MoveDown", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.MoveUpInSelection, typeof(WorksheetView).GetMethod("MoveUp", BindingFlags.NonPublic | BindingFlags.Instance));

        #endregion

        CommandManager.Register(CommandCode.Merge, typeof(WorksheetView).GetMethod("Merge", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FillDown, typeof(WorksheetView).GetMethod("FillDown", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FillRight, typeof(WorksheetView).GetMethod("FillRight", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FormatCells, typeof(WorksheetView).GetMethod("FormatCells", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.Find, typeof(WorksheetView).GetMethod("Find", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FlashFill, typeof(WorksheetView).GetMethod("FlashFill", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.EnterDate, typeof(WorksheetView).GetMethod("EnterDate", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.EnterTime, typeof(WorksheetView).GetMethod("EnterTime", BindingFlags.NonPublic | BindingFlags.Instance));

        #region Format

        

        CommandManager.Register(CommandCode.FormatBold, typeof(WorksheetView).GetMethod("FormatBold", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FormatItalic, typeof(WorksheetView).GetMethod("FormatItalic", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FormatUnderline, typeof(WorksheetView).GetMethod("FormatUnderline", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.FormatStrikeout, typeof(WorksheetView).GetMethod("FormatStrikeout", BindingFlags.NonPublic | BindingFlags.Instance));
        #endregion

        CommandManager.Register(CommandCode.ZoomIn, typeof(WorksheetView).GetMethod("ZoomIn", BindingFlags.NonPublic | BindingFlags.Instance));
        CommandManager.Register(CommandCode.ZoomOut, typeof(WorksheetView).GetMethod("ZoomOut", BindingFlags.NonPublic | BindingFlags.Instance));

    }
}