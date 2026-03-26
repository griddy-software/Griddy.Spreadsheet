using System;
using System.Collections.Generic;
using Griddy.CalcEngine.Functions;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Virtual Machine for executing instruction sequences
    /// </summary>
    internal class CalcVM
    {
        private readonly ICalcDataProvider _calcDataProvider;
        private readonly CalcContext _calcContext;
        private readonly Stack<object> _stack;

        public CalcVM(ICalcDataProvider calcDataProvider, CalcContext? calcContext = null)
        {
            _calcDataProvider = calcDataProvider;
            _calcContext = calcContext ?? CalcContext.None;
            _stack = new Stack<object>();
        }

        /// <summary>
        /// Execute instruction sequence
        /// </summary>
        public object Execute(InstructionSequence sequence)
        {
            _stack.Clear();

            int pc = 0; // Program counter
            var instructions = sequence.Instructions;
            var constants = sequence.Constants;

            while (pc < instructions.Count)
            {
                var instruction = instructions[pc];
                pc++;

                switch (instruction.OpCode)
                {
                    // Constants
                    case OpCode.LOAD_NUMBER:
                    case OpCode.LOAD_STRING:
                    case OpCode.LOAD_BOOLEAN:
                    case OpCode.LOAD_ERROR:
                        {
                            int constIndex = (int)instruction.Operand!;
                            _stack.Push(constants[constIndex]);
                            break;
                        }

                    case OpCode.LOAD_NULL:
                        _stack.Push(null!);
                        break;

                    // References
                    case OpCode.LOAD_CELL:
                        {
                            int constIndex = (int)instruction.Operand!;
                            string cellRef = (string)constants[constIndex];
                            object value = _calcDataProvider.GetValue(cellRef);
                            _stack.Push(value);
                            break;
                        }

                    case OpCode.LOAD_RANGE:
                        {
                            int[] indices = (int[])instruction.Operand!;
                            string start = (string)constants[indices[0]];
                            string end = (string)constants[indices[1]];
                            string rangeRef = $"{start}:{end}";
                            object value = _calcDataProvider.GetValue(rangeRef);
                            _stack.Push(value);
                            break;
                        }

                    case OpCode.LOAD_ARRAY:
                        {
                            // Operand contains dimensions: [rows, cols, totalElements]
                            int dimsIndex = (int)instruction.Operand!;
                            int[] dims = (int[])constants[dimsIndex];
                            int rows = dims[0];
                            int cols = dims[1];
                            int totalElements = dims[2];

                            // Pop all elements from stack (they were pushed in row-major order)
                            var array = new List<List<object>>();
                            var tempElements = new List<object>();

                            // Pop elements in reverse order
                            for (int i = 0; i < totalElements; i++)
                            {
                                tempElements.Insert(0, _stack.Pop());
                            }

                            // Reconstruct array structure
                            int index = 0;
                            for (int r = 0; r < rows; r++)
                            {
                                var row = new List<object>();
                                for (int c = 0; c < cols; c++)
                                {
                                    if (index < tempElements.Count)
                                    {
                                        row.Add(tempElements[index++]);
                                    }
                                }
                                array.Add(row);
                            }

                            _stack.Push(array);
                            break;
                        }

                    // Arithmetic
                    case OpCode.ADD:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalArithmetic(left, right, "+"));
                            break;
                        }

                    case OpCode.SUB:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalArithmetic(left, right, "-"));
                            break;
                        }

                    case OpCode.MUL:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalArithmetic(left, right, "*"));
                            break;
                        }

                    case OpCode.DIV:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalArithmetic(left, right, "/"));
                            break;
                        }

                    case OpCode.POW:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            double baseNum = Convert.ToDouble(left);
                            double exponentNum = Convert.ToDouble(right);
                            _stack.Push(Math.Pow(baseNum, exponentNum));
                            break;
                        }

                    // Comparisons
                    case OpCode.EQ:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, "="));
                            break;
                        }

                    case OpCode.NE:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, "<>"));
                            break;
                        }

                    case OpCode.LT:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, "<"));
                            break;
                        }

                    case OpCode.LE:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, "<="));
                            break;
                        }

                    case OpCode.GT:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, ">"));
                            break;
                        }

                    case OpCode.GE:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push(EvalComparison(left, right, ">="));
                            break;
                        }

                    // String operations
                    case OpCode.CONCAT:
                        {
                            object right = _stack.Pop();
                            object left = _stack.Pop();
                            _stack.Push($"{left}{right}");
                            break;
                        }

                    // Unary operations
                    case OpCode.NEG:
                        {
                            object operand = _stack.Pop();
                            double v = Convert.ToDouble(operand);
                            _stack.Push(-v);
                            break;
                        }

                    case OpCode.POS:
                        {
                            // No-op, but keep for compatibility
                            break;
                        }

                    case OpCode.PERCENT:
                        {
                            object operand = _stack.Pop();
                            double v = Convert.ToDouble(operand);
                            _stack.Push(v / 100.0);
                            break;
                        }

                    // Function calls
                    case OpCode.CALL_FUNCTION:
                        {
                            int[] data = (int[])instruction.Operand!;
                            int nameIndex = data[0];
                            int argCount = data[1];

                            string functionName = (string)constants[nameIndex];

                            // Pop arguments (in reverse order)
                            var args = new object[argCount];
                            for (int i = argCount - 1; i >= 0; i--)
                            {
                                args[i] = _stack.Pop();
                            }

                            Function? function = FunctionManager.GetFunction(functionName.ToUpper());
                            if (function != null)
                            {
                                object result = function.Execute(_calcContext, args);
                                _stack.Push(result);
                            }
                            else
                            {
                                _stack.Push("#NAME?");
                            }
                            break;
                        }

                    // Stack operations
                    case OpCode.DUP:
                        {
                            object top = _stack.Peek();
                            _stack.Push(top);
                            break;
                        }

                    case OpCode.POP:
                        _stack.Pop();
                        break;

                    case OpCode.SWAP:
                        {
                            object top = _stack.Pop();
                            object second = _stack.Pop();
                            _stack.Push(top);
                            _stack.Push(second);
                            break;
                        }

                    // Return
                    case OpCode.RET:
                        if (_stack.Count > 0)
                        {
                            return _stack.Pop();
                        }
                        return null!;

                    default:
                        throw new NotSupportedException($"Unsupported opcode: {instruction.OpCode}");
                }
            }

            // Return top of stack if any
            return _stack.Count > 0 ? _stack.Pop() : null!;
        }

        private bool EvalComparison(object left, object right, string op)
        {
            // Prefer numeric comparison so e.g. MOD(...) (double) vs literal 0 (int) works — Double.CompareTo(int) throws in .NET.
            try
            {
                double ld = Convert.ToDouble(left);
                double rd = Convert.ToDouble(right);
                int cmp = ld.CompareTo(rd);
                return op switch
                {
                    "=" => cmp == 0,
                    "<>" => cmp != 0,
                    ">" => cmp > 0,
                    "<" => cmp < 0,
                    ">=" => cmp >= 0,
                    "<=" => cmp <= 0,
                    _ => throw new NotSupportedException($"Unsupported operator: {op}")
                };
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
            {
                // fall through
            }

            if (left is bool lb && right is bool rb)
            {
                int result = lb.CompareTo(rb);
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

            if (left is IComparable lc && right is IComparable rc)
            {
                int result = lc.CompareTo(rc);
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

            int strCmp = string.CompareOrdinal(left?.ToString(), right?.ToString());
            return op switch
            {
                "=" => strCmp == 0,
                "<>" => strCmp != 0,
                ">" => strCmp > 0,
                "<" => strCmp < 0,
                ">=" => strCmp >= 0,
                "<=" => strCmp <= 0,
                _ => throw new NotSupportedException($"Unsupported operator: {op}")
            };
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
                throw new ArgumentException("Incompatible types for arithmetic operation", ex);
            }
        }
    }
}

