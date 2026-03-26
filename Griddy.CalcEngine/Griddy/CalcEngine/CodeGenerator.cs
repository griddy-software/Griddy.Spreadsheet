using System;
using System.Collections.Generic;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Code generator: converts AST to instruction sequence
    /// </summary>
    internal class CodeGenerator
    {
        public CodeGenerator()
        {
        }

        public InstructionSequence Generate(AstNode node)
        {
            // Create a new sequence for each generation to avoid state pollution
            var sequence = new InstructionSequence();
            GenerateNode(node, sequence);
            sequence.Add(OpCode.RET);
            return sequence;
        }

        private void GenerateNode(AstNode node, InstructionSequence sequence)
        {
            switch (node)
            {
                case NumberNode n:
                    GenerateNumber(n, sequence);
                    break;
                case StringNode s:
                    GenerateString(s, sequence);
                    break;
                case BooleanNode b:
                    GenerateBoolean(b, sequence);
                    break;
                case ErrorNode e:
                    GenerateError(e, sequence);
                    break;
                case CellReferenceNode c:
                    GenerateCellReference(c, sequence);
                    break;
                case RangeReferenceNode r:
                    GenerateRangeReference(r, sequence);
                    break;
                case FunctionCallNode f:
                    GenerateFunctionCall(f, sequence);
                    break;
                case BinaryOpNode b:
                    GenerateBinaryOp(b, sequence);
                    break;
                case UnaryOpNode u:
                    GenerateUnaryOp(u, sequence);
                    break;
                case PercentNode p:
                    GeneratePercent(p, sequence);
                    break;
                case ArrayConstantNode a:
                    GenerateArrayConstant(a, sequence);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported AST node type: {node.GetType()}");
            }
        }

        private void GenerateNumber(NumberNode node, InstructionSequence sequence)
        {
            // Parse the number and add as constant
            object value;
            string numText = node.Value;
            if (numText.Contains('.') || numText.Contains("e") || numText.Contains("E"))
            {
                value = double.Parse(numText);
            }
            else
            {
                value = int.Parse(numText);
            }

            int constIndex = sequence.AddConstant(value);
            sequence.Add(OpCode.LOAD_NUMBER, constIndex);
        }

        private void GenerateString(StringNode node, InstructionSequence sequence)
        {
            int constIndex = sequence.AddConstant(node.Value);
            sequence.Add(OpCode.LOAD_STRING, constIndex);
        }

        private void GenerateBoolean(BooleanNode node, InstructionSequence sequence)
        {
            int constIndex = sequence.AddConstant(node.Value);
            sequence.Add(OpCode.LOAD_BOOLEAN, constIndex);
        }

        private void GenerateError(ErrorNode node, InstructionSequence sequence)
        {
            int constIndex = sequence.AddConstant(node.Value);
            sequence.Add(OpCode.LOAD_ERROR, constIndex);
        }

        private void GenerateCellReference(CellReferenceNode node, InstructionSequence sequence)
        {
            int constIndex = sequence.AddConstant(node.Reference);
            sequence.Add(OpCode.LOAD_CELL, constIndex);
        }

        private void GenerateRangeReference(RangeReferenceNode node, InstructionSequence sequence)
        {
            int startIndex = sequence.AddConstant(node.Start);
            int endIndex = sequence.AddConstant(node.End);
            sequence.Add(OpCode.LOAD_RANGE, new[] { startIndex, endIndex });
        }

        private void GenerateFunctionCall(FunctionCallNode node, InstructionSequence sequence)
        {
            // Generate code for all arguments (in order)
            foreach (var arg in node.Arguments)
            {
                GenerateNode(arg, sequence);
            }

            // Call function with argument count
            int nameIndex = sequence.AddConstant(node.Name);
            sequence.Add(OpCode.CALL_FUNCTION, new[] { nameIndex, node.Arguments.Count });
        }

        private void GenerateBinaryOp(BinaryOpNode node, InstructionSequence sequence)
        {
            // Generate left operand
            GenerateNode(node.Left, sequence);

            // Generate right operand
            GenerateNode(node.Right, sequence);

            // Generate operation
            OpCode op = node.Operator switch
            {
                "+" => OpCode.ADD,
                "-" => OpCode.SUB,
                "*" => OpCode.MUL,
                "/" => OpCode.DIV,
                "^" => OpCode.POW,
                "=" => OpCode.EQ,
                "<>" => OpCode.NE,
                "<" => OpCode.LT,
                "<=" => OpCode.LE,
                ">" => OpCode.GT,
                ">=" => OpCode.GE,
                "&" => OpCode.CONCAT,
                _ => throw new NotSupportedException($"Unsupported binary operator: {node.Operator}")
            };

            sequence.Add(op);
        }

        private void GenerateUnaryOp(UnaryOpNode node, InstructionSequence sequence)
        {
            // Generate operand
            GenerateNode(node.Operand, sequence);

            // Generate operation
            OpCode op = node.Operator switch
            {
                "+" => OpCode.POS,
                "-" => OpCode.NEG,
                _ => throw new NotSupportedException($"Unsupported unary operator: {node.Operator}")
            };

            sequence.Add(op);
        }

        private void GeneratePercent(PercentNode node, InstructionSequence sequence)
        {
            // Generate operand
            GenerateNode(node.Operand, sequence);

            // Apply percent
            sequence.Add(OpCode.PERCENT);
        }

        private void GenerateArrayConstant(ArrayConstantNode node, InstructionSequence sequence)
        {
            // Generate all elements
            int totalElements = 0;
            foreach (var row in node.Rows)
            {
                foreach (var cell in row)
                {
                    GenerateNode(cell, sequence);
                    totalElements++;
                }
            }

            // Store dimensions
            int rows = node.Rows.Count;
            int cols = node.Rows.Count > 0 ? node.Rows[0].Count : 0;

            // Create array structure
            int dimsIndex = sequence.AddConstant(new[] { rows, cols, totalElements });
            sequence.Add(OpCode.LOAD_ARRAY, dimsIndex);
        }
    }
}

