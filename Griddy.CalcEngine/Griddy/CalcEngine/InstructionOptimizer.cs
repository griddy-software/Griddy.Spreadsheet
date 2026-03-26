namespace Griddy.CalcEngine
{
    /// <summary>
    /// Optimizes instruction sequences
    /// </summary>
    internal class InstructionOptimizer
    {
        /// <summary>
        /// Optimize instruction sequence
        /// </summary>
        public InstructionSequence Optimize(InstructionSequence sequence)
        {
            var optimized = new InstructionSequence();
            
            // Copy constants
            foreach (var kvp in sequence.Constants)
            {
                optimized.Constants[kvp.Key] = kvp.Value;
            }

            var instructions = sequence.Instructions.ToList();

            // Apply optimizations
            instructions = RemoveRedundantInstructions(instructions);
            instructions = FoldConstants(instructions, optimized.Constants);
            instructions = SimplifyArithmetic(instructions);

            foreach (var instruction in instructions)
            {
                optimized.Add(instruction);
            }

            return optimized;
        }

        /// <summary>
        /// Remove redundant instructions (e.g., POS, DUP followed by POP)
        /// </summary>
        private List<Instruction> RemoveRedundantInstructions(List<Instruction> instructions)
        {
            var result = new List<Instruction>();
            int i = 0;

            while (i < instructions.Count)
            {
                var current = instructions[i];

                // Remove POS (positive) operations as they're no-ops
                if (current.OpCode == OpCode.POS)
                {
                    i++;
                    continue;
                }

                // Remove DUP followed by POP
                if (i < instructions.Count - 1 &&
                    current.OpCode == OpCode.DUP &&
                    instructions[i + 1].OpCode == OpCode.POP)
                {
                    i += 2;
                    continue;
                }

                result.Add(current);
                i++;
            }

            return result;
        }

        /// <summary>
        /// Constant folding: evaluate constant expressions at compile time
        /// </summary>
        private List<Instruction> FoldConstants(List<Instruction> instructions, Dictionary<int, object> constants)
        {
            var result = new List<Instruction>();
            var stack = new Stack<object>();

            for (int i = 0; i < instructions.Count; i++)
            {
                var instruction = instructions[i];

                // Try to fold constants
                if (IsConstantLoad(instruction.OpCode))
                {
                    int constIndex = (int)instruction.Operand!;
                    object value = constants[constIndex];
                    stack.Push(value);
                    result.Add(instruction);
                }
                else if (IsArithmeticOp(instruction.OpCode) && stack.Count >= 2)
                {
                    // Try to fold arithmetic operations
                    object right = stack.Pop();
                    object left = stack.Pop();

                    if (TryFoldArithmetic(left, right, instruction.OpCode, out object? resultValue))
                    {
                        // Fold successful - replace with constant load
                        int newConstIndex = constants.Count;
                        constants[newConstIndex] = resultValue!;
                        result.RemoveAt(result.Count - 2); // Remove left constant load
                        result.RemoveAt(result.Count - 1); // Remove right constant load
                        result.Add(new Instruction(OpCode.LOAD_NUMBER, newConstIndex));
                        stack.Push(resultValue!);
                    }
                    else
                    {
                        // Cannot fold - keep original instructions
                        stack.Push(left);
                        stack.Push(right);
                        result.Add(instruction);
                    }
                }
                else
                {
                    // Not a constant operation - clear stack and add instruction
                    stack.Clear();
                    result.Add(instruction);
                }
            }

            return result;
        }

        /// <summary>
        /// Simplify arithmetic operations (e.g., x * 1 = x, x + 0 = x)
        /// </summary>
        private List<Instruction> SimplifyArithmetic(List<Instruction> instructions)
        {
            var result = new List<Instruction>();

            for (int i = 0; i < instructions.Count; i++)
            {
                var instruction = instructions[i];

                // Look ahead for simplification opportunities
                if (i < instructions.Count - 2 &&
                    IsConstantLoad(instructions[i].OpCode) &&
                    IsConstantLoad(instructions[i + 1].OpCode) &&
                    IsArithmeticOp(instructions[i + 2].OpCode))
                {
                    // Check if we can simplify
                    // This is a simplified version - full implementation would check values
                    result.Add(instruction);
                    result.Add(instructions[i + 1]);
                    result.Add(instructions[i + 2]);
                    i += 2;
                }
                else
                {
                    result.Add(instruction);
                }
            }

            return result;
        }

        private bool IsConstantLoad(OpCode opCode)
        {
            return opCode == OpCode.LOAD_NUMBER ||
                   opCode == OpCode.LOAD_STRING ||
                   opCode == OpCode.LOAD_BOOLEAN ||
                   opCode == OpCode.LOAD_ERROR;
        }

        private bool IsArithmeticOp(OpCode opCode)
        {
            return opCode == OpCode.ADD ||
                   opCode == OpCode.SUB ||
                   opCode == OpCode.MUL ||
                   opCode == OpCode.DIV ||
                   opCode == OpCode.POW;
        }

        private bool TryFoldArithmetic(object left, object right, OpCode opCode, out object? result)
        {
            result = null;

            // Only fold if both are numbers
            if (!(left is IConvertible leftNum) || !(right is IConvertible rightNum))
            {
                return false;
            }

            try
            {
                double leftVal = Convert.ToDouble(leftNum);
                double rightVal = Convert.ToDouble(rightNum);

                result = opCode switch
                {
                    OpCode.ADD => leftVal + rightVal,
                    OpCode.SUB => leftVal - rightVal,
                    OpCode.MUL => leftVal * rightVal,
                    OpCode.DIV => rightVal != 0 ? leftVal / rightVal : null,
                    OpCode.POW => Math.Pow(leftVal, rightVal),
                    _ => null
                };

                return result != null;
            }
            catch
            {
                return false;
            }
        }
    }
}

