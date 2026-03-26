namespace Griddy.CalcEngine;

public interface ICalcDataProvider
{
    object? GetValue(string key);
    void SetValue(string key, object? value);
}
