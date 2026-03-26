using System;
using System.Collections.Generic;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Instruction opcodes for the VM
    /// </summary>
    public enum OpCode : byte
    {
        // Constants
        LOAD_NUMBER,        // Load number constant
        LOAD_STRING,        // Load string constant
        LOAD_BOOLEAN,       // Load boolean constant
        LOAD_ERROR,         // Load error constant
        LOAD_NULL,          // Load null

        // Variables/References
        LOAD_CELL,          // Load cell reference value
        LOAD_RANGE,         // Load range reference value

        // Arithmetic operations
        ADD,                // Addition
        SUB,                // Subtraction
        MUL,                // Multiplication
        DIV,                // Division
        POW,                // Power (exponentiation)
        MOD,                // Modulo

        // Comparison operations
        EQ,                 // Equal
        NE,                 // Not equal
        LT,                 // Less than
        LE,                 // Less than or equal
        GT,                 // Greater than
        GE,                 // Greater than or equal

        // Logical operations
        AND,                // Logical AND
        OR,                 // Logical OR
        NOT,                // Logical NOT

        // String operations
        CONCAT,             // String concatenation (&)

        // Unary operations
        NEG,                // Negation (-)
        POS,                // Positive (+)
        PERCENT,            // Percent (%)

        // Function calls
        CALL_FUNCTION,      // Call function with n arguments

        // Array operations
        LOAD_ARRAY,         // Load array constant
        ARRAY_GET,          // Get element from array

        // Stack operations
        DUP,                // Duplicate top of stack
        POP,                // Pop from stack
        SWAP,               // Swap top two stack elements

        // Control flow (for future use)
        JMP,                // Jump
        JMP_IF_TRUE,        // Jump if true
        JMP_IF_FALSE,       // Jump if false

        // Return
        RET,                // Return from function
    }

    /// <summary>
    /// Instruction representation
    /// </summary>
    public class Instruction
    {
        public OpCode OpCode { get; }
        public object? Operand { get; }

        public Instruction(OpCode opCode, object? operand = null)
        {
            OpCode = opCode;
            Operand = operand;
        }

        public override string ToString()
        {
            return Operand != null ? $"{OpCode}({Operand})" : OpCode.ToString();
        }
    }

    /// <summary>
    /// Instruction sequence (bytecode)
    /// </summary>
    public class InstructionSequence
    {
        public List<Instruction> Instructions { get; }
        public Dictionary<int, object> Constants { get; }

        public InstructionSequence()
        {
            Instructions = new List<Instruction>();
            Constants = new Dictionary<int, object>();
        }

        public void Add(OpCode opCode, object? operand = null)
        {
            Instructions.Add(new Instruction(opCode, operand));
        }

        public void Add(Instruction instruction)
        {
            Instructions.Add(instruction);
        }

        public int AddConstant(object constant)
        {
            int index = Constants.Count;
            Constants[index] = constant;
            return index;
        }
    }
}

