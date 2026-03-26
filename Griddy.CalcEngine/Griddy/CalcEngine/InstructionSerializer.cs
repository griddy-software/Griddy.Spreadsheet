using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Serializes and deserializes instruction sequences
    /// </summary>
    internal class InstructionSerializer
    {
        /// <summary>
        /// Serialize instruction sequence to JSON
        /// </summary>
        public string SerializeToJson(InstructionSequence sequence)
        {
            var data = new
            {
                Constants = sequence.Constants,
                Instructions = sequence.Instructions.Select(inst => new
                {
                    OpCode = inst.OpCode.ToString(),
                    Operand = SerializeOperand(inst.Operand)
                }).ToList()
            };

            return JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = false
            });
        }

        /// <summary>
        /// Deserialize instruction sequence from JSON
        /// </summary>
        public InstructionSequence DeserializeFromJson(string json)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var sequence = new InstructionSequence();

            // Deserialize constants
            if (root.TryGetProperty("Constants", out var constantsElement))
            {
                foreach (var prop in constantsElement.EnumerateObject())
                {
                    int index = int.Parse(prop.Name);
                    object value = DeserializeValue(prop.Value);
                    sequence.Constants[index] = value;
                }
            }

            // Deserialize instructions
            if (root.TryGetProperty("Instructions", out var instructionsElement))
            {
                foreach (var instElement in instructionsElement.EnumerateArray())
                {
                    string opCodeStr = instElement.GetProperty("OpCode").GetString()!;
                    OpCode opCode = Enum.Parse<OpCode>(opCodeStr);

                    object? operand = null;
                    if (instElement.TryGetProperty("Operand", out var operandElement))
                    {
                        operand = DeserializeOperand(operandElement);
                    }

                    sequence.Add(new Instruction(opCode, operand));
                }
            }

            return sequence;
        }

        /// <summary>
        /// Serialize instruction sequence to binary format
        /// </summary>
        public byte[] SerializeToBinary(InstructionSequence sequence)
        {
            using var ms = new MemoryStream();
            using var writer = new BinaryWriter(ms, Encoding.UTF8);

            // Write constants count
            writer.Write(sequence.Constants.Count);
            foreach (var kvp in sequence.Constants)
            {
                writer.Write(kvp.Key);
                WriteValue(writer, kvp.Value);
            }

            // Write instructions count
            writer.Write(sequence.Instructions.Count);
            foreach (var instruction in sequence.Instructions)
            {
                writer.Write((byte)instruction.OpCode);
                WriteOperand(writer, instruction.Operand);
            }

            return ms.ToArray();
        }

        /// <summary>
        /// Deserialize instruction sequence from binary format
        /// </summary>
        public InstructionSequence DeserializeFromBinary(byte[] data)
        {
            using var ms = new MemoryStream(data);
            using var reader = new BinaryReader(ms, Encoding.UTF8);

            var sequence = new InstructionSequence();

            // Read constants
            int constCount = reader.ReadInt32();
            for (int i = 0; i < constCount; i++)
            {
                int index = reader.ReadInt32();
                object value = ReadValue(reader);
                sequence.Constants[index] = value;
            }

            // Read instructions
            int instCount = reader.ReadInt32();
            for (int i = 0; i < instCount; i++)
            {
                OpCode opCode = (OpCode)reader.ReadByte();
                object? operand = ReadOperand(reader);
                sequence.Add(new Instruction(opCode, operand));
            }

            return sequence;
        }

        private object? SerializeOperand(object? operand)
        {
            if (operand == null) return null;
            if (operand is int || operand is double || operand is bool || operand is string)
                return operand;
            if (operand is int[] arr)
                return arr;
            return operand.ToString();
        }

        private object? DeserializeOperand(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Null)
                return null;

            if (element.ValueKind == JsonValueKind.Number)
            {
                if (element.TryGetInt32(out int intVal))
                    return intVal;
                return element.GetDouble();
            }

            if (element.ValueKind == JsonValueKind.String)
                return element.GetString();

            if (element.ValueKind == JsonValueKind.True)
                return true;

            if (element.ValueKind == JsonValueKind.False)
                return false;

            if (element.ValueKind == JsonValueKind.Array)
            {
                var list = new List<int>();
                foreach (var item in element.EnumerateArray())
                {
                    list.Add(item.GetInt32());
                }
                return list.ToArray();
            }

            return null;
        }

        private object DeserializeValue(JsonElement element)
        {
            return DeserializeOperand(element) ?? throw new InvalidOperationException("Cannot deserialize null value");
        }

        private void WriteValue(BinaryWriter writer, object value)
        {
            switch (value)
            {
                case int i:
                    writer.Write((byte)0);
                    writer.Write(i);
                    break;
                case double d:
                    writer.Write((byte)1);
                    writer.Write(d);
                    break;
                case bool b:
                    writer.Write((byte)2);
                    writer.Write(b);
                    break;
                case string s:
                    writer.Write((byte)3);
                    writer.Write(s);
                    break;
                default:
                    writer.Write((byte)4);
                    writer.Write(value.ToString() ?? "");
                    break;
            }
        }

        private object ReadValue(BinaryReader reader)
        {
            byte type = reader.ReadByte();
            return type switch
            {
                0 => reader.ReadInt32(),
                1 => reader.ReadDouble(),
                2 => reader.ReadBoolean(),
                3 => reader.ReadString(),
                4 => reader.ReadString(),
                _ => throw new InvalidOperationException($"Unknown value type: {type}")
            };
        }

        private void WriteOperand(BinaryWriter writer, object? operand)
        {
            if (operand == null)
            {
                writer.Write((byte)0);
                return;
            }

            if (operand is int i)
            {
                writer.Write((byte)1);
                writer.Write(i);
            }
            else if (operand is int[] arr)
            {
                writer.Write((byte)2);
                writer.Write(arr.Length);
                foreach (var item in arr)
                {
                    writer.Write(item);
                }
            }
            else
            {
                writer.Write((byte)3);
                writer.Write(operand.ToString() ?? "");
            }
        }

        private object? ReadOperand(BinaryReader reader)
        {
            byte type = reader.ReadByte();
            switch (type)
            {
                case 0:
                    return null;
                case 1:
                    return reader.ReadInt32();
                case 2:
                    {
                        int len = reader.ReadInt32();
                        var arr = new int[len];
                        for (int i = 0; i < len; i++)
                        {
                            arr[i] = reader.ReadInt32();
                        }
                        return arr;
                    }
                case 3:
                    return reader.ReadString();
                default:
                    throw new InvalidOperationException($"Unknown operand type: {type}");
            }
        }
    }
}

