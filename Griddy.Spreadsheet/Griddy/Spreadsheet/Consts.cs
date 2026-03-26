namespace Griddy.Spreadsheet;

internal sealed class Consts
{
	public static readonly System.Drawing.Font DefaultFont = new System.Drawing.Font("宋体", 11);
	// default font name
	public static readonly string DefaultFontName = "宋体";
	// default font size
	public static readonly float DefaultFontSize = 11f;
	// default color
	public static readonly Color DefaultColor = Color.Black;

	
	#region Worksheet

	/// <summary>
	/// 默认行头宽度
	/// </summary>
	public const short DefaultRowHeaderWidth = 80;

	/// <summary>
	/// 默认列头高度
	/// </summary>
	public const short DefaultColumnHeaderHeight = 49;

	/// <summary>
	/// 工作表设置中的默认列宽（字符单位，取整），与 <see cref="UnitConverter.DefaultColumnWidthCharacters"/> 对齐。
	/// </summary>
	public const short DefaultColumnWidth = 8;

	/// <summary>
	/// 工作表设置中的默认行高（磅，取整），与 <see cref="UnitConverter.DefaultRowHeightPoints"/> 对齐。
	/// </summary>
	public const short DefaultRowHeight = 15;

	/// <summary>
	/// 最小的行高
	/// </summary>
	public static readonly int MinRowHeight = 5;

	/// <summary>
	/// 最大的行高（磅），根据 Excel 规范：最大支持 409 磅
	/// </summary>
	public const int MaxRowHeight = 409;

	//最小的列宽
	public static readonly int MinColumnWidth = 1000;
	//最大的列宽（字符），根据 Excel 规范：最大支持 255 个字符
	public const int MaxColumnWidth = 255;

	public static readonly int MaxRow = 1048576;
	public static readonly int MaxColumn = 16384;

	public static readonly Color DefaultHeaderBackgroudColor = Color.FromArgb(230, 230, 230);
	public static readonly Color DefaultHeaderBorderColor = Color.FromArgb(172, 172, 172);
	public static readonly Color DefaultHeaderLineColor = Color.FromArgb(0xCC, 0xCC, 0xCC);
	public static readonly Color DefaultWorksheetBackgroundColor = Color.FromArgb(255, 255, 255);

	public static readonly Color DefaultCellForegroundColor = Color.FromArgb(0xEE, 0xEE, 0xEE);
	public static readonly Color DefaultBorderColor = Color.FromArgb(0x00, 0x00, 0x00);
	public static readonly Color DefaultGridlineColor = Color.FromArgb(212, 212, 212);

	public static readonly Color DefaultSelectionBackColor =  Color.FromArgb(78,0xc7, 0xc7, 0xc7);
	public static readonly Color DefaultSelectionBorderColor = Color.FromArgb(33, 115, 70);
	public const float DefaultSelectionBorderPenWidth = 2.0f;
	public static readonly BorderStyle DefaultBorderStyle = BorderStyle.None;


	public const int MaxWorksheetNameLength = 31;

	/// <summary>
	/// 单元格可以包含的字符总数，根据 Excel 规范：最大支持 32,767 个字符
	/// </summary>
	public static readonly int MaxCellTextLength = 32767;
	
	public static readonly int MaxCellTextDisplayLength = 100;
	public static readonly int MaxCellTextDisplayLengthForToolTip = 1000;
	public static readonly int MaxMergeCellCount = 1024;
	
	/// <summary>
	/// 唯一单元格格式个数/单元格样式个数，根据 Excel 规范：最大支持 65,490 个唯一单元格格式
	/// </summary>
	public const int MaxCellFormatCount = 65490;
	
	/// <summary>
	/// 填充样式最大个数，根据 Excel 规范：最大支持 256 个填充样式
	/// </summary>
	public const int MaxFillCount = 256;
	
	/// <summary>
	/// 线条粗细和样式个数，根据 Excel 规范：最大支持 256 个边框样式（线条粗细和样式的组合）
	/// </summary>
	public const int MaxBorderStyleCount = 256;
	
	#endregion
}