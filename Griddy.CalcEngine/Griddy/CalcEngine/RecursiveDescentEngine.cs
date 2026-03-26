namespace Griddy.CalcEngine
{
    /// <summary>
    /// Calculate engine using recursive descent parser and VM execution
    /// </summary>
    public sealed class RecursiveDescentEngine
    {
        public ICalcDataProvider CalcDataProvider { get; set; } = new DefaultCalcDataProvider();
        public bool EnableOptimization { get; set; } = true;

        /// <summary>
        /// When set, <c>ROW()</c> and <c>COLUMN()</c> with no reference use this 1-based cell address (Excel semantics).
        /// </summary>
        public (int Row, int Column)? FormulaCell { get; set; }

        private readonly CodeGenerator _codeGenerator;
        private readonly InstructionOptimizer _optimizer;
        private readonly InstructionSerializer _serializer;

        public RecursiveDescentEngine()
        {
            new FunctionRegistry(); // Initialize function registry
            _codeGenerator = new CodeGenerator();
            _optimizer = new InstructionOptimizer();
            _serializer = new InstructionSerializer();
        }

        /// <summary>
        /// Evaluates an expression using recursive descent parser and VM
        /// </summary>
        public object? Evaluate(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return null;
            }

            // Remove leading '=' if present
            if (expression.TrimStart().StartsWith("="))
            {
                expression = expression.Trim().Substring(1);
            }

            try
            {
                // Parse to AST
                var ast = ParseToAst(expression);

                // Generate instructions
                var instructions = _codeGenerator.Generate(ast);

                // Optimize instructions
                if (EnableOptimization)
                {
                    instructions = _optimizer.Optimize(instructions);
                }

                // Execute with VM
                var vm = new CalcVM(CalcDataProvider, BuildCalcContext());
                return vm.Execute(instructions);
            }
            catch (DivideByZeroException)
            {
                return FormulaError.DIV0;
            }
            catch (Exception ex)
            {
                // Return error value or throw based on your error handling strategy
                return $"#ERROR: {ex.Message}";
            }
        }

        /// <summary>
        /// Compiles expression to instruction sequence (can be saved and reused)
        /// </summary>
        public InstructionSequence Compile(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                throw new ArgumentException("Expression cannot be null or empty", nameof(expression));
            }

            // Remove leading '=' if present
            if (expression.TrimStart().StartsWith("="))
            {
                expression = expression.Trim().Substring(1);
            }

            // Parse to AST
            var ast = ParseToAst(expression);

            // Generate instructions
            var instructions = _codeGenerator.Generate(ast);

            // Optimize instructions
            if (EnableOptimization)
            {
                instructions = _optimizer.Optimize(instructions);
            }

            return instructions;
        }

        /// <summary>
        /// Executes a pre-compiled instruction sequence
        /// </summary>
        public object? Execute(InstructionSequence instructions)
        {
            try
            {
                var vm = new CalcVM(CalcDataProvider, BuildCalcContext());
                return vm.Execute(instructions);
            }
            catch (DivideByZeroException)
            {
                return FormulaError.DIV0;
            }
            catch (Exception ex)
            {
                return $"#ERROR: {ex.Message}";
            }
        }

        /// <summary>
        /// Saves instruction sequence to JSON
        /// </summary>
        public string SaveToJson(InstructionSequence instructions)
        {
            return _serializer.SerializeToJson(instructions);
        }

        /// <summary>
        /// Loads instruction sequence from JSON
        /// </summary>
        public InstructionSequence LoadFromJson(string json)
        {
            return _serializer.DeserializeFromJson(json);
        }

        /// <summary>
        /// Saves instruction sequence to binary format
        /// </summary>
        public byte[] SaveToBinary(InstructionSequence instructions)
        {
            return _serializer.SerializeToBinary(instructions);
        }

        /// <summary>
        /// Loads instruction sequence from binary format
        /// </summary>
        public InstructionSequence LoadFromBinary(byte[] data)
        {
            return _serializer.DeserializeFromBinary(data);
        }

        /// <summary>
        /// Checks if a formula is valid
        /// </summary>
        public bool IsValidFormula(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return false;
            }

            // Remove leading '=' if present
            if (expression.TrimStart().StartsWith("="))
            {
                expression = expression.Trim().Substring(1);
            }

            try
            {
                ParseToAst(expression);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private AstNode ParseToAst(string expression)
        {
            var lexer = new RecursiveDescentLexer(expression);
            var parser = new RecursiveDescentParser(lexer);
            return parser.ParseFormula();
        }

        private CalcContext BuildCalcContext()
        {
            if (FormulaCell is { } c)
                return CalcContext.ForCell(c.Row, c.Column);
            return CalcContext.None;
        }
    }
}

