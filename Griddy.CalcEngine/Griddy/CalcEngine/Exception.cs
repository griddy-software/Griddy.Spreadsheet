namespace Griddy.CalcEngine;

public class CircularReferenceException : Exception
{
    public CircularReferenceException(string message) : base(message)
    {
    }
}