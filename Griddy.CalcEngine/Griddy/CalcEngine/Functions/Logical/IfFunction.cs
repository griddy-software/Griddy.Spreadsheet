namespace Griddy.CalcEngine.Functions
{
    internal class IfFunction : Function
    {
        public override string Name => "IF";

        protected override object? ExecuteInternal(CalcContext calContext, object[]? arguments)
        {
            if (arguments == null || arguments.Length != 3)
            {
                throw new ArgumentException("IF function requires exactly 3 arguments.");
            }

            object condition = arguments[0];
            object trueResult = arguments[1];
            object falseResult = arguments[2];

            return Convert.ToBoolean(condition) ? trueResult : falseResult;
        }
    }
}