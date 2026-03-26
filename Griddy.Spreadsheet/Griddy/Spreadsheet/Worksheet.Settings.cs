namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    public IWorksheet.IWorksheetSettings Settings { get; } = new WorksheetSettings();

    internal class WorksheetSettings : IWorksheet.IWorksheetSettings
    {
        private bool _isShowRowHeader = true;

        public bool ShowRowHeader
        {
            get => _isShowRowHeader;
            set
            {
                if (_isShowRowHeader == value) return;
                _isShowRowHeader = value;
            }
        }

        private bool _isShowColumnHeader = true;

        public bool ShowColumnHeader
        {
            get => _isShowColumnHeader;
            set
            {
                if (_isShowColumnHeader == value) return;
                _isShowColumnHeader = value;
            }
        }

        private bool _verticalGridLine = true;

        public bool VerticalGridLine
        {
            get => _verticalGridLine;
            set
            {
                if (_verticalGridLine == value) return;
                _verticalGridLine = value;
            }
        }

        private bool _horizontalGridLine = true;

        public bool HorizontalGridLine
        {
            get => _horizontalGridLine;
            set
            {
                if (_horizontalGridLine == value) return;
                _horizontalGridLine = value;
            }
        }

        private short _defaultRowHeight = Consts.DefaultRowHeight;

        public short DefaultRowHeight
        {
            get => _defaultRowHeight;
            set
            {
                if (_defaultRowHeight == value) return;
                _defaultRowHeight = value;
            }
        }

        private short _defaultColumnWidth = Consts.DefaultColumnWidth;

        public short DefaultColumnWidth
        {
            get => _defaultColumnWidth;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), @"Column width cannot be negative");
                if (value > MaxColumnWidth)
                    throw new ArgumentOutOfRangeException(nameof(value),
                        $@"Column width cannot be greater than {MaxColumnWidth}");
                if (_defaultColumnWidth == value) return;
                _defaultColumnWidth = value;
            }
        }

        private int _defaultRowHeaderWidth = Consts.DefaultRowHeaderWidth;

        public int DefaultRowHeaderWidth
        {
            get => _defaultRowHeaderWidth;
            set
            {
                if (_defaultRowHeaderWidth == value) return;
                _defaultRowHeaderWidth = value;
            }
        }

        private int _defaultColumnHeaderHeight = Consts.DefaultColumnHeaderHeight;

        public int DefaultColumnHeaderHeight
        {
            get => _defaultColumnHeaderHeight;
            set
            {
                if (_defaultColumnHeaderHeight == value)
                {
                    return;
                }

                _defaultColumnHeaderHeight = value;
            }
        }

        private int _maxRowHeight = Consts.MaxRowHeight;

        public int MaxRowHeight
        {
            get => _maxRowHeight;
            set
            {
                if (_maxRowHeight == value) return;
                _maxRowHeight = value;
            }
        }

        private int _maxColumnWidth = Consts.MaxColumnWidth;

        public int MaxColumnWidth
        {
            get => _maxColumnWidth;
            set
            {
                if (_maxColumnWidth == value) return;
                _maxColumnWidth = value;
            }
        }
    }
}