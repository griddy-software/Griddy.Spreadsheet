namespace Griddy.Spreadsheet;

/// <summary>
/// 表示富文本中的一个文本片段（run）
/// </summary>
public class RichTextRun
{
    /// <summary>
    /// 文本内容
    /// </summary>
    public string Text { get; set; } = string.Empty;
    
    /// <summary>
    /// 字体属性（可选，如果为 null 则使用单元格的默认字体）
    /// </summary>
    public IFont? Font { get; set; }
}

/// <summary>
/// 表示富文本内容，包含多个格式化的文本片段
/// </summary>
public class RichText
{
    private readonly List<RichTextRun> _runs = new();
    
    /// <summary>
    /// 获取所有文本片段
    /// </summary>
    public IReadOnlyList<RichTextRun> Runs => _runs;
    
    /// <summary>
    /// 获取纯文本内容（所有片段文本的拼接）
    /// </summary>
    public string Text => string.Join("", _runs.Select(r => r.Text));
    
    /// <summary>
    /// 添加一个文本片段
    /// </summary>
    public RichText AddRun(string text, IFont? font = null)
    {
        _runs.Add(new RichTextRun { Text = text, Font = font });
        return this;
    }
    
    /// <summary>
    /// 添加一个文本片段（使用字体属性）
    /// </summary>
    public RichText AddRun(string text, Color? color = null, bool? bold = null, bool? italic = null, bool? underline = null, float? size = null)
    {
        Font? font = null;
        if (color.HasValue || bold.HasValue || italic.HasValue || underline.HasValue || size.HasValue)
        {
            font = new Font
            {
                Color = color ?? Color.Empty,
                Bold = bold ?? false,
                Italic = italic ?? false,
                Underline = underline ?? false,
                Size = size ?? 0
            };
        }
        
        _runs.Add(new RichTextRun { Text = text, Font = font });
        return this;
    }
    
    /// <summary>
    /// 清空所有文本片段
    /// </summary>
    public void Clear()
    {
        _runs.Clear();
    }
    
    /// <summary>
    /// 获取文本片段数量
    /// </summary>
    public int Count => _runs.Count;
    
    /// <summary>
    /// 检查是否为空
    /// </summary>
    public bool IsEmpty => _runs.Count == 0 || _runs.All(r => string.IsNullOrEmpty(r.Text));
}

