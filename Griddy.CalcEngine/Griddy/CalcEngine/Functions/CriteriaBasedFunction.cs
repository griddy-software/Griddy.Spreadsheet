namespace Griddy.CalcEngine.Functions;

/// <summary>
/// 基类，提供基于条件的函数（如 SUMIF, SUMIFS, COUNTIF, COUNTIFS）共用的辅助方法
/// </summary>
internal abstract class CriteriaBasedFunction : Function
{
    /// <summary>
    /// 将值展平为可枚举集合
    /// </summary>
    protected IEnumerable<object> FlattenToEnumerable(object value)
    {
        if (value is IEnumerable<object> enumerable)
        {
            foreach (var item in enumerable)
            {
                if (item is IEnumerable<object> subEnumerable)
                {
                    foreach (var subItem in FlattenToEnumerable(item))
                    {
                        yield return subItem;
                    }
                }
                else
                {
                    yield return item;
                }
            }
        }
        else
        {
            yield return value;
        }
    }

    /// <summary>
    /// 解析条件字符串
    /// </summary>
    protected Criteria ParseCriteria(object criteria)
    {
        if (criteria == null)
        {
            return new Criteria { Type = CriteriaType.Equals, Value = null };
        }

        string criteriaStr = criteria.ToString() ?? string.Empty;

        // Check for comparison operators
        if (criteriaStr.StartsWith(">="))
        {
            string valueStr = criteriaStr.Substring(2).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.GreaterThanOrEqual, NumericValue = numValue };
            }
        }
        else if (criteriaStr.StartsWith("<="))
        {
            string valueStr = criteriaStr.Substring(2).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.LessThanOrEqual, NumericValue = numValue };
            }
        }
        else if (criteriaStr.StartsWith("<>"))
        {
            string valueStr = criteriaStr.Substring(2).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.NotEquals, NumericValue = numValue };
            }
            return new Criteria { Type = CriteriaType.NotEquals, Value = valueStr };
        }
        else if (criteriaStr.StartsWith(">"))
        {
            string valueStr = criteriaStr.Substring(1).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.GreaterThan, NumericValue = numValue };
            }
        }
        else if (criteriaStr.StartsWith("<"))
        {
            string valueStr = criteriaStr.Substring(1).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.LessThan, NumericValue = numValue };
            }
        }
        else if (criteriaStr.StartsWith("="))
        {
            string valueStr = criteriaStr.Substring(1).Trim();
            if (double.TryParse(valueStr, out double numValue))
            {
                return new Criteria { Type = CriteriaType.Equals, NumericValue = numValue };
            }
            return new Criteria { Type = CriteriaType.Equals, Value = valueStr };
        }

        // Try to parse as number
        if (double.TryParse(criteriaStr, out double numericCriteria))
        {
            return new Criteria { Type = CriteriaType.Equals, NumericValue = numericCriteria };
        }

        // Default to string equality
        return new Criteria { Type = CriteriaType.Equals, Value = criteriaStr };
    }

    /// <summary>
    /// 检查值是否匹配条件
    /// </summary>
    protected bool MatchesCriteria(object value, Criteria criteria)
    {
        if (value == null)
        {
            return criteria.Type == CriteriaType.Equals && criteria.Value == null;
        }

        switch (criteria.Type)
        {
            case CriteriaType.Equals:
                if (criteria.Value != null)
                {
                    return value.ToString()?.Equals(criteria.Value, StringComparison.OrdinalIgnoreCase) == true;
                }
                if (double.TryParse(value.ToString(), out double valueNum))
                {
                    return Math.Abs(valueNum - criteria.NumericValue) < 0.0000001; // Floating point comparison
                }
                return false;

            case CriteriaType.NotEquals:
                if (criteria.Value != null)
                {
                    return !value.ToString()?.Equals(criteria.Value, StringComparison.OrdinalIgnoreCase) == true;
                }
                if (double.TryParse(value.ToString(), out double valueNum2))
                {
                    return Math.Abs(valueNum2 - criteria.NumericValue) >= 0.0000001;
                }
                return true;

            case CriteriaType.GreaterThan:
                if (double.TryParse(value.ToString(), out double valueNum3))
                {
                    return valueNum3 > criteria.NumericValue;
                }
                return false;

            case CriteriaType.LessThan:
                if (double.TryParse(value.ToString(), out double valueNum4))
                {
                    return valueNum4 < criteria.NumericValue;
                }
                return false;

            case CriteriaType.GreaterThanOrEqual:
                if (double.TryParse(value.ToString(), out double valueNum5))
                {
                    return valueNum5 >= criteria.NumericValue;
                }
                return false;

            case CriteriaType.LessThanOrEqual:
                if (double.TryParse(value.ToString(), out double valueNum6))
                {
                    return valueNum6 <= criteria.NumericValue;
                }
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// 条件类
    /// </summary>
    protected class Criteria
    {
        public CriteriaType Type { get; set; }
        public double NumericValue { get; set; }
        public string? Value { get; set; }
    }

    /// <summary>
    /// 条件类型枚举
    /// </summary>
    protected enum CriteriaType
    {
        Equals,
        NotEquals,
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual
    }
}

