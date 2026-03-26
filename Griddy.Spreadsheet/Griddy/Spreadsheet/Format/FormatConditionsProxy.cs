using System.Collections;
using System.Collections.Generic;

namespace Griddy.Spreadsheet.Format;


public sealed class FormatConditionsProxy : List<IFormatCondition>, IFormatConditions, IEnumerable<IFormatCondition>
{
    private readonly Range _range;
    private readonly List<FormatCondition> _conditions = new();

    internal FormatConditionsProxy(Range range)
    {
        _range = range ?? throw new ArgumentNullException(nameof(range));
    }

    /// <summary>
    /// 添加新的条件格式
    /// </summary>
    /// <param name="type">条件格式类型</param>
    /// <param name="operator">操作符</param>
    /// <param name="formula1">第一个公式</param>
    /// <param name="formula2">第二个公式（用于 Between/NotBetween）</param>
    /// <returns>新创建的条件格式</returns>
    public IFormatCondition Add(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "",
        string formula2 = "")
    {
        // 验证操作符和公式的兼容性
        ValidateOperatorAndFormulas(@operator, formula1, formula2);

        var condition = new FormatCondition(this, type, @operator, formula1, formula2);
        _conditions.Add(condition);

        //todo: 应用格式
        // condition.ApplyFormat();

        return condition;
    }

    /// <summary>
    /// 删除所有条件格式
    /// </summary>
    public void Delete()
    {
        _conditions.Clear();
        // TODO: 可能需要清除已应用的格式
    }

    /// <summary>
    /// 获取条件格式的数量
    /// </summary>
    public int Count => _conditions.Count;

    /// <summary>
    /// 通过索引获取条件格式
    /// </summary>
    public IFormatCondition this[int index]
    {
        get
        {
            if (index < 0 || index >= _conditions.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _conditions[index];
        }
    }

    /// <summary>
    /// 移除指定的条件格式（内部方法）
    /// </summary>
    internal void RemoveCondition(FormatCondition condition)
    {
        _conditions.Remove(condition);
    }

    /// <summary>
    /// 验证操作符和公式的兼容性
    /// </summary>
    private void ValidateOperatorAndFormulas(XlFormatConditionOperator @operator, string formula1, string formula2)
    {
        bool requiresTwoFormulas = @operator == XlFormatConditionOperator.xlBetween ||
                                   @operator == XlFormatConditionOperator.xlNotBetween;

        if (requiresTwoFormulas && string.IsNullOrEmpty(formula2))
        {
            throw new ArgumentException(
                $"操作符 {@operator} 需要提供两个公式（formula1 和 formula2）。", nameof(formula2));
        }

        if (!requiresTwoFormulas && !string.IsNullOrEmpty(formula2))
        {
            // 警告：提供了 formula2 但操作符不需要
            // 可以选择忽略或抛出异常
        }
    }

    /// <summary>
    /// 评估并应用所有条件格式到范围中的单元格
    /// </summary>
    internal void EvaluateAndApplyAll()
    {
        foreach (var condition in _conditions)
        {
            //todo: 应用格式
            // condition.ApplyFormat();
        }
    }

    /// <summary>
    /// 获取枚举器
    /// </summary>
    public IEnumerator<IFormatCondition> GetEnumerator()
    {
        return _conditions.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public bool Equals(IFormatConditions? other)
    {
        throw new NotImplementedException();
    }

    public object Clone()
    {
        throw new NotImplementedException();
    }
}

