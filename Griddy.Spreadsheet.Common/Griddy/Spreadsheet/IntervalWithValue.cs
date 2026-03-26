using System;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 带值的区间结构（用于查询结果）
/// </summary>
/// <typeparam name="TValue">区间关联的值类型</typeparam>
public class IntervalWithValue<TValue> : IEquatable<IntervalWithValue<TValue>>
{
    public IntervalULong Interval { get; set; }
    public TValue Value { get; set; }

    public IntervalWithValue(IntervalULong interval, TValue value)
    {
        Interval = interval;
        Value = value;
    }

    public IntervalWithValue(UInt32 start, UInt32 end, TValue value)
    {
        Interval = new IntervalULong(start, end);
        Value = value;
    }

    public ulong Start
    {
        get => Interval.Start;
        set => Interval = new IntervalULong(value, Interval.End);
    }

    public ulong End
    {
        get => Interval.End;
        set => Interval = new IntervalULong(Interval.Start, value);
    }

    public bool Equals(IntervalWithValue<TValue>? other)
    {
        if (other == null)
            return false;
        return Interval.Equals(other.Interval) && (Value is null ? other.Value is null : Value.Equals(other.Value));
    }

    public override bool Equals(object? obj)
    {
        return obj is IntervalWithValue<TValue> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Interval, Value);
    }

    public override string ToString()
    {
        return $"{Interval} -> {Value}";
    }
}