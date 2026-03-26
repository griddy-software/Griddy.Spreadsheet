namespace Griddy.CalcEngine.Functions;

internal abstract class Function : IFunction
{
    public abstract string Name { get; }

    public object? Execute(CalcContext calcContext)
    {
        try
        {
            object? result = ExecuteInternal(calcContext, null);
            if (result is Exception exception)
            {
                throw exception;
            }
            return result;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    public object Execute(CalcContext calcContext, object[] arguments)
    {
        try
        {

            object? result = ExecuteInternal(calcContext, arguments);
            if (result is Exception exception)
            {
                throw exception;
            }
            else
            {
                return result;
            }
        }
        catch (Exception ex)
        {
            return ex;
        }
    }
    protected abstract object ExecuteInternal(CalcContext calcContext, object[]? arguments);
}
