namespace Griddy.Spreadsheet;

/// <summary>
/// 单位转换工具类
/// 提供行高、列宽在不同单位之间的转换（兼容 Excel 格式）
/// </summary>
public static class UnitConverter
{
    #region Constants
    
    /// <summary>
    /// 1 点 = 20 twips
    /// </summary>
    private const double TwipsPerPoint = 20.0;
    
    /// <summary>
    /// 1 字符宽度 ≈ 5.25 点
    /// Excel 默认字符宽度约为 7 像素，1 点 = 4/3 像素
    /// 所以 1 字符宽度 = 7 / (4/3) = 5.25 点
    /// </summary>
    private const double PointsPerCharacter = 5.25;
    
    /// <summary>
    /// 系统 DPI（每英寸点数）
    /// 默认值为 96 DPI（Windows 标准 DPI）
    /// 应在系统启动时通过 SetDpi 方法设置
    /// </summary>
    private static double _dpi = 96.0;
    
    /// <summary>
    /// 标准 DPI（96 DPI）
    /// </summary>
    private const double StandardDpi = 96.0;
    
    /// <summary>
    /// 1 点 = 4/3 像素（在 96 DPI 下）
    /// 这是 Windows 标准 DPI 下的转换比例
    /// </summary>
    private const double PixelsPerPointAtStandardDpi = 4.0 / 3.0;
    
    /// <summary>
    /// 1 像素 = 3/4 点（在 96 DPI 下）
    /// </summary>
    private const double PointsPerPixelAtStandardDpi = 3.0 / 4.0;
    
    /// <summary>
    /// 获取当前 DPI 下的每点像素数
    /// 计算公式：PixelsPerPoint = (4/3) * (DPI / 96)
    /// </summary>
    private static double PixelsPerPoint => PixelsPerPointAtStandardDpi * (_dpi / StandardDpi);
    
    /// <summary>
    /// 获取当前 DPI 下的每像素点数
    /// 计算公式：PointsPerPixel = (3/4) * (96 / DPI)
    /// </summary>
    private static double PointsPerPixel => PointsPerPixelAtStandardDpi * (StandardDpi / _dpi);
    
    /// <summary>
    /// 获取当前 DPI 下的每字符宽度像素数
    /// 计算公式：PixelsPerCharacter = 5.25 点 * PixelsPerPoint
    /// 在 96 DPI 下，1 字符宽度 ≈ 7 像素
    /// </summary>
    private static double PixelsPerCharacter => PointsPerCharacter * PixelsPerPoint;
    
    /// <summary>
    /// Excel 默认行高（点）。新工作簿通常为 15 pt（约 20 px @96 DPI）；旧版曾用 35 会显得行过高。
    /// </summary>
    public const double DefaultRowHeightPoints = 15.0;
    
    /// <summary>
    /// Excel 默认列宽（字符单位，Calibri 11 下约 8.43）。曾用 15 会比 Excel 空表宽约近一倍。
    /// </summary>
    public const double DefaultColumnWidthCharacters = 8.43;
    
    #endregion
    
    #region DPI Configuration
    
    /// <summary>
    /// 设置系统 DPI（每英寸点数）
    /// 应在系统启动时调用此方法设置正确的 DPI 值
    /// </summary>
    /// <param name="dpi">DPI 值（每英寸点数），通常为 96、120、144、192 等</param>
    /// <exception cref="ArgumentOutOfRangeException">当 DPI 值小于或等于 0 时抛出</exception>
    public static void SetDpi(double dpi)
    {
        if (dpi <= 0)
            throw new ArgumentOutOfRangeException(nameof(dpi), "DPI must be greater than 0");
        
        _dpi = dpi;
    }
    
    /// <summary>
    /// 获取当前设置的 DPI 值
    /// </summary>
    /// <returns>当前 DPI 值（每英寸点数）</returns>
    public static double GetDpi()
    {
        return _dpi;
    }
    
    #endregion
    
    #region Row Height Conversions (Points ↔ Twips)
    
    /// <summary>
    /// 将行高从点（points）转换为 twips
    /// Excel 文件格式中行高以 twips 存储
    /// </summary>
    /// <param name="points">行高（点）</param>
    /// <returns>行高（twips）</returns>
    public static short PointsToTwips(double points)
    {
        return (short)(points * TwipsPerPoint);
    }
    
    /// <summary>
    /// 将行高从 twips 转换为点（points）
    /// </summary>
    /// <param name="twips">行高（twips）</param>
    /// <returns>行高（点）</returns>
    public static double TwipsToPoints(short twips)
    {
        return twips / TwipsPerPoint;
    }
    
    /// <summary>
    /// 将行高从 twips 转换为点（points）
    /// </summary>
    /// <param name="twips">行高（twips）</param>
    /// <returns>行高（点）</returns>
    public static double TwipsToPoints(int twips)
    {
        return twips / TwipsPerPoint;
    }
    
    #endregion
    
    #region Column Width Conversions (Character Units ↔ Points)
    
    /// <summary>
    /// 将列宽从字符单位转换为点（points）
    /// </summary>
    /// <param name="characterWidth">列宽（字符单位）</param>
    /// <returns>列宽（点）</returns>
    public static double CharacterWidthToPoints(double characterWidth)
    {
        return characterWidth * PointsPerCharacter;
    }
    
    /// <summary>
    /// 将列宽从字符单位转换为点（points）
    /// </summary>
    /// <param name="characterWidth">列宽（字符单位）</param>
    /// <returns>列宽（点）</returns>
    public static double CharacterWidthToPoints(short characterWidth)
    {
        return characterWidth * PointsPerCharacter;
    }
    
    /// <summary>
    /// 将列宽从点（points）转换为字符单位
    /// </summary>
    /// <param name="points">列宽（点）</param>
    /// <returns>列宽（字符单位）</returns>
    public static double PointsToCharacterWidth(double points)
    {
        return points / PointsPerCharacter;
    }
    
    #endregion
    
    #region Column Width Conversions (Character Units ↔ Pixels)
    
    /// <summary>
    /// 将列宽从字符单位转换为逻辑像素（pixels）
    /// 在 96 DPI 下，1 字符宽度 ≈ 7 像素
    /// </summary>
    /// <param name="characterWidth">列宽（字符单位）</param>
    /// <returns>逻辑像素值</returns>
    public static double CharacterWidthToPixels(double characterWidth)
    {
        return characterWidth * PixelsPerCharacter;
    }
    
    /// <summary>
    /// 将列宽从字符单位转换为逻辑像素（pixels）
    /// 在 96 DPI 下，1 字符宽度 ≈ 7 像素
    /// </summary>
    /// <param name="characterWidth">列宽（字符单位）</param>
    /// <returns>逻辑像素值（整数）</returns>
    public static int CharacterWidthToPixelsInt(double characterWidth)
    {
        return (int)Math.Round(characterWidth * PixelsPerCharacter);
    }
    
    /// <summary>
    /// 将逻辑像素（pixels）转换为字符单位
    /// 在 96 DPI 下，1 像素 ≈ 1/7 字符宽度
    /// </summary>
    /// <param name="pixels">逻辑像素值</param>
    /// <returns>列宽（字符单位）</returns>
    public static double PixelsToCharacterWidth(double pixels)
    {
        return pixels / PixelsPerCharacter;
    }
    
    /// <summary>
    /// 将逻辑像素（pixels）转换为字符单位
    /// 在 96 DPI 下，1 像素 ≈ 1/7 字符宽度
    /// </summary>
    /// <param name="pixels">逻辑像素值（整数）</param>
    /// <returns>列宽（字符单位）</returns>
    public static double PixelsToCharacterWidth(int pixels)
    {
        return pixels / PixelsPerCharacter;
    }
    
    #endregion
    
    #region Pixel Conversions (Points ↔ Pixels)
    
    /// <summary>
    /// 将点（points）转换为逻辑像素（pixels）
    /// 在 96 DPI 下，1 点 = 4/3 像素
    /// </summary>
    /// <param name="points">点值</param>
    /// <returns>逻辑像素值</returns>
    public static double PointsToPixels(double points)
    {
        return points * PixelsPerPoint;
    }
    
    /// <summary>
    /// 将点（points）转换为逻辑像素（pixels）
    /// 在 96 DPI 下，1 点 = 4/3 像素
    /// </summary>
    /// <param name="points">点值</param>
    /// <returns>逻辑像素值（整数）</returns>
    public static int PointsToPixelsInt(double points)
    {
        return (int)Math.Round(points * PixelsPerPoint);
    }
    
    /// <summary>
    /// 将逻辑像素（pixels）转换为点（points）
    /// 在 96 DPI 下，1 像素 = 3/4 点
    /// </summary>
    /// <param name="pixels">逻辑像素值</param>
    /// <returns>点值</returns>
    public static double PixelsToPoints(double pixels)
    {
        return pixels * PointsPerPixel;
    }
    
    /// <summary>
    /// 将逻辑像素（pixels）转换为点（points）
    /// 在 96 DPI 下，1 像素 = 3/4 点
    /// </summary>
    /// <param name="pixels">逻辑像素值（整数）</param>
    /// <returns>点值</returns>
    public static double PixelsToPoints(int pixels)
    {
        return pixels * PointsPerPixel;
    }
    
    #endregion
    
    #region Default Values
    
    /// <summary>
    /// 获取默认行高（点）
    /// </summary>
    /// <returns>默认行高（点）</returns>
    public static double GetDefaultRowHeightPoints()
    {
        return DefaultRowHeightPoints;
    }
    
    /// <summary>
    /// 获取默认行高（twips）
    /// </summary>
    /// <returns>默认行高（twips）</returns>
    public static short GetDefaultRowHeightTwips()
    {
        return PointsToTwips(DefaultRowHeightPoints);
    }
    
    /// <summary>
    /// 获取默认列宽（字符单位）
    /// </summary>
    /// <returns>默认列宽（字符单位）</returns>
    public static double GetDefaultColumnWidthCharacters()
    {
        return DefaultColumnWidthCharacters;
    }
    
    /// <summary>
    /// 获取默认列宽（点）
    /// </summary>
    /// <returns>默认列宽（点）</returns>
    public static double GetDefaultColumnWidthPoints()
    {
        return CharacterWidthToPoints(DefaultColumnWidthCharacters);
    }
    
    #endregion
}

