using Griddy.CalcEngine.Functions;

namespace Griddy.CalcEngine
{
    internal class FunctionRegistry
    {
        public static FunctionManager FunctionManager { get; } = new FunctionManager();

        static FunctionRegistry()
        {
            RegisterFunctions();
        }

        internal static void RegisterFunctions()
        {
            #region Math & Trig Functions
            FunctionManager.RegisterFunction(new SumFunction());
            FunctionManager.RegisterFunction(new SumIfFunction());
            FunctionManager.RegisterFunction(new AverageFunction());
            // FunctionManager.RegisterFunction(new MinFunction());
            FunctionManager.RegisterFunction(new MaxFunction());
            FunctionManager.RegisterFunction(new RoundFunction());
            FunctionManager.RegisterFunction(new IntFunction());
            FunctionManager.RegisterFunction(new RandFunction());
            FunctionManager.RegisterFunction(new ModFunction());
            #endregion

            #region Lookup & Reference
            FunctionManager.RegisterFunction(new RowFunction());
            FunctionManager.RegisterFunction(new ColumnFunction());
            FunctionManager.RegisterFunction(new ColFunction());
            #endregion

            #region Logical Functions
            FunctionManager.RegisterFunction(new IfFunction());
            FunctionManager.RegisterFunction(new AndFunction());
            FunctionManager.RegisterFunction(new OrFunction());
            FunctionManager.RegisterFunction(new FalseFunction());
            FunctionManager.RegisterFunction(new IferrorFunction());
            #endregion

            #region Text Functions
            FunctionManager.RegisterFunction(new ConcatFunction());
            FunctionManager.RegisterFunction(new LeftFunction());
            FunctionManager.RegisterFunction(new LeftbFunction());
            FunctionManager.RegisterFunction(new RightFunction());
            FunctionManager.RegisterFunction(new RightbFunction());
            FunctionManager.RegisterFunction(new LenFunction());
            FunctionManager.RegisterFunction(new LenbFunction());
            #endregion
        }
    }
}
