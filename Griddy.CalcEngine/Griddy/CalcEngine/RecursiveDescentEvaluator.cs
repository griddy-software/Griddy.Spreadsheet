using Griddy.CalcEngine.Functions;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Evaluator for recursive descent parser AST
    /// </summary>
    internal class RecursiveDescentEvaluator
    {
        private readonly ICalcDataProvider _calcDataProvider;

        public RecursiveDescentEvaluator(ICalcDataProvider calcDataProvider)
        {
            _calcDataProvider = calcDataProvider;
        }

        public object Evaluate(AstNode node)
        {
            return node switch
            {
                NumberNode n => EvaluateNumber(n),
                StringNode s => EvaluateString(s),
                BooleanNode b => EvaluateBoolean(b),
                ErrorNode e => EvaluateError(e),
                CellReferenceNode c => EvaluateCellReference(c),
                RangeReferenceNode r => EvaluateRangeReference(r),
                FunctionCallNode f => EvaluateFunctionCall(f),
                BinaryOpNode b => EvaluateBinaryOp(b),
                UnaryOpNode u => EvaluateUnaryOp(u),
                PercentNode p => EvaluatePercent(p),
                ArrayConstantNode a => EvaluateArrayConstant(a),
                _ => throw new NotSupportedException($"Unsupported AST node type: {node.GetType()}")
            };
        }

        private object EvaluateNumber(NumberNode node)
        {
            string numText = node.Value;
            if (numText.Contains('.') || numText.Contains("e") || numText.Contains("E"))
            {
                return double.Parse(numText);
            }
            else
            {
                return int.Parse(numText);
            }
        }

        private object EvaluateString(StringNode node)
        {
            return node.Value;
        }

        private object EvaluateBoolean(BooleanNode node)
        {
            return node.Value;
        }

        private object EvaluateError(ErrorNode node)
        {
            return node.Value;
        }

        private object EvaluateCellReference(CellReferenceNode node)
        {
            return _calcDataProvider.GetValue(node.Reference);
        }

        private object EvaluateRangeReference(RangeReferenceNode node)
        {
            string rangeRef = $"{node.Start}:{node.End}";
            return _calcDataProvider.GetValue(rangeRef);
        }

        private object EvaluateFunctionCall(FunctionCallNode node)
        {
            string name = node.Name;
            var args = new List<object>();
            foreach (var arg in node.Arguments)
            {
                args.Add(Evaluate(arg));
            }

            Function? function = FunctionManager.GetFunction(name.ToUpper());
            if (function != null)
            {
                return function.Execute(null, args.ToArray());
            }

            return "#NAME?";
        }

        private object EvaluateBinaryOp(BinaryOpNode node)
        {
            object left = Evaluate(node.Left);
            object right = Evaluate(node.Right);

            return node.Operator switch
            {
                "=" => EvalComparison(left, right, "="),
                "<>" => EvalComparison(left, right, "<>"),
                "<=" => EvalComparison(left, right, "<="),
                ">=" => EvalComparison(left, right, ">="),
                "<" => EvalComparison(left, right, "<"),
                ">" => EvalComparison(left, right, ">"),
                "&" => $"{left}{right}",
                "+" => EvalArithmetic(left, right, "+"),
                "-" => EvalArithmetic(left, right, "-"),
                "*" => EvalArithmetic(left, right, "*"),
                "/" => EvalArithmetic(left, right, "/"),
                "^" => EvalPower(left, right),
                _ => throw new NotSupportedException($"Unsupported binary operator: {node.Operator}")
            };
        }

        private object EvaluateUnaryOp(UnaryOpNode node)
        {
            object operand = Evaluate(node.Operand);
            double v = Convert.ToDouble(operand);

            return node.Operator switch
            {
                "+" => v,
                "-" => -v,
                _ => throw new NotSupportedException($"Unsupported unary operator: {node.Operator}")
            };
        }

        private object EvaluatePercent(PercentNode node)
        {
            object value = Evaluate(node.Operand);
            double v = Convert.ToDouble(value);
            return v / 100.0;
        }

        private object EvaluateArrayConstant(ArrayConstantNode node)
        {
            var result = new List<List<object>>();
            foreach (var row in node.Rows)
            {
                var rowValues = new List<object>();
                foreach (var cell in row)
                {
                    rowValues.Add(Evaluate(cell));
                }
                result.Add(rowValues);
            }
            return result;
        }

        private bool EvalComparison(object left, object right, string op)
        {
            if (left is IComparable leftComparable && right is IComparable rightComparable)
            {
                int result = leftComparable.CompareTo(rightComparable);
                return op switch
                {
                    "=" => result == 0,
                    "<>" => result != 0,
                    ">" => result > 0,
                    "<" => result < 0,
                    ">=" => result >= 0,
                    "<=" => result <= 0,
                    _ => throw new NotSupportedException($"Unsupported operator: {op}")
                };
            }

            throw new ArgumentException("Incompatible types for comparison");
        }

        private object EvalArithmetic(object left, object right, string op)
        {
            try
            {
                double leftNum = Convert.ToDouble(left);
                double rightNum = Convert.ToDouble(right);

                return op switch
                {
                    "+" => leftNum + rightNum,
                    "-" => leftNum - rightNum,
                    "*" => leftNum * rightNum,
                    "/" => rightNum != 0 ? leftNum / rightNum : throw new DivideByZeroException(),
                    _ => throw new NotSupportedException($"Unsupported operator: {op}")
                };
            }
            catch (Exception ex) when (ex is InvalidCastException || ex is FormatException || ex is OverflowException)
            {
                return new ArgumentException("Incompatible types for arithmetic operation", ex);
            }
        }

        private object EvalPower(object left, object right)
        {
            double baseNum = Convert.ToDouble(left);
            double exponentNum = Convert.ToDouble(right);
            return Math.Pow(baseNum, exponentNum);
        }
    }
}

