using System.Collections.Generic;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// AST node types
    /// </summary>
    internal abstract class AstNode
    {
    }

    internal class NumberNode : AstNode
    {
        public string Value { get; }
        public NumberNode(string value) => Value = value;
    }

    internal class StringNode : AstNode
    {
        public string Value { get; }
        public StringNode(string value) => Value = value;
    }

    internal class BooleanNode : AstNode
    {
        public bool Value { get; }
        public BooleanNode(bool value) => Value = value;
    }

    internal class ErrorNode : AstNode
    {
        public string Value { get; }
        public ErrorNode(string value) => Value = value;
    }

    internal class CellReferenceNode : AstNode
    {
        public string Reference { get; }
        public CellReferenceNode(string reference) => Reference = reference;
    }

    internal class RangeReferenceNode : AstNode
    {
        public string Start { get; }
        public string End { get; }
        public RangeReferenceNode(string start, string end)
        {
            Start = start;
            End = end;
        }
    }

    internal class FunctionCallNode : AstNode
    {
        public string Name { get; }
        public List<AstNode> Arguments { get; }
        public FunctionCallNode(string name, List<AstNode> arguments)
        {
            Name = name;
            Arguments = arguments;
        }
    }

    internal class BinaryOpNode : AstNode
    {
        public AstNode Left { get; }
        public string Operator { get; }
        public AstNode Right { get; }
        public BinaryOpNode(AstNode left, string op, AstNode right)
        {
            Left = left;
            Operator = op;
            Right = right;
        }
    }

    internal class UnaryOpNode : AstNode
    {
        public string Operator { get; }
        public AstNode Operand { get; }
        public UnaryOpNode(string op, AstNode operand)
        {
            Operator = op;
            Operand = operand;
        }
    }

    internal class PercentNode : AstNode
    {
        public AstNode Operand { get; }
        public PercentNode(AstNode operand) => Operand = operand;
    }

    internal class ArrayConstantNode : AstNode
    {
        public List<List<AstNode>> Rows { get; }
        public ArrayConstantNode(List<List<AstNode>> rows) => Rows = rows;
    }

    /// <summary>
    /// Recursive descent parser
    /// </summary>
    internal class RecursiveDescentParser
    {
        private readonly RecursiveDescentLexer _lexer;
        private Token _currentToken;

        public RecursiveDescentParser(RecursiveDescentLexer lexer)
        {
            _lexer = lexer;
            _currentToken = _lexer.NextToken();
        }

        private void Eat(TokenType tokenType)
        {
            if (_currentToken.Type == tokenType)
            {
                _currentToken = _lexer.NextToken();
            }
            else
            {
                throw new InvalidOperationException($"Expected {tokenType}, got {_currentToken.Type} at position {_currentToken.Position}");
            }
        }

        // formula: expr EOF
        public AstNode ParseFormula()
        {
            var result = ParseExpr();
            Eat(TokenType.EOF);
            return result;
        }

        // expr: concat_expr (('=' | '<>' | '<=' | '>=' | '<' | '>') concat_expr)*
        private AstNode ParseExpr()
        {
            AstNode left = ParseConcatExpr();

            while (_currentToken.Type == TokenType.EQUAL ||
                   _currentToken.Type == TokenType.NOT_EQUAL ||
                   _currentToken.Type == TokenType.LESS_EQUAL ||
                   _currentToken.Type == TokenType.GREATER_EQUAL ||
                   _currentToken.Type == TokenType.LESS ||
                   _currentToken.Type == TokenType.GREATER)
            {
                string op = _currentToken.Value;
                Eat(_currentToken.Type);
                AstNode right = ParseConcatExpr();
                left = new BinaryOpNode(left, op, right);
            }

            return left;
        }

        // concat_expr: add_expr ('&' add_expr)*
        private AstNode ParseConcatExpr()
        {
            AstNode left = ParseAddExpr();

            while (_currentToken.Type == TokenType.AMPERSAND)
            {
                Eat(TokenType.AMPERSAND);
                AstNode right = ParseAddExpr();
                left = new BinaryOpNode(left, "&", right);
            }

            return left;
        }

        // add_expr: mult_expr (('+' | '-') mult_expr)*
        private AstNode ParseAddExpr()
        {
            AstNode left = ParseMultExpr();

            while (_currentToken.Type == TokenType.PLUS || _currentToken.Type == TokenType.MINUS)
            {
                string op = _currentToken.Value;
                Eat(_currentToken.Type);
                AstNode right = ParseMultExpr();
                left = new BinaryOpNode(left, op, right);
            }

            return left;
        }

        // mult_expr: pow_expr (('*' | '/') pow_expr)*
        private AstNode ParseMultExpr()
        {
            AstNode left = ParsePowExpr();

            while (_currentToken.Type == TokenType.MULTIPLY || _currentToken.Type == TokenType.DIVIDE)
            {
                string op = _currentToken.Value;
                Eat(_currentToken.Type);
                AstNode right = ParsePowExpr();
                left = new BinaryOpNode(left, op, right);
            }

            return left;
        }

        // pow_expr: unary_expr ('^' pow_expr)?  (right-associative)
        private AstNode ParsePowExpr()
        {
            AstNode left = ParseUnaryExpr();

            if (_currentToken.Type == TokenType.POWER)
            {
                Eat(TokenType.POWER);
                AstNode right = ParsePowExpr(); // Right-associative
                return new BinaryOpNode(left, "^", right);
            }

            return left;
        }

        // unary_expr: ('+' | '-') unary_expr | percent_expr
        private AstNode ParseUnaryExpr()
        {
            if (_currentToken.Type == TokenType.PLUS || _currentToken.Type == TokenType.MINUS)
            {
                string op = _currentToken.Value;
                Eat(_currentToken.Type);
                AstNode operand = ParseUnaryExpr();
                return new UnaryOpNode(op, operand);
            }

            return ParsePercentExpr();
        }

        // percent_expr: primary '%'?
        private AstNode ParsePercentExpr()
        {
            AstNode node = ParsePrimary();

            if (_currentToken.Type == TokenType.PERCENT)
            {
                Eat(TokenType.PERCENT);
                return new PercentNode(node);
            }

            return node;
        }

        // primary: constant | function_call | reference | array_constant | '(' expr ')'
        private AstNode ParsePrimary()
        {
            switch (_currentToken.Type)
            {
                case TokenType.NUMBER:
                    return ParseConstant();
                case TokenType.STRING:
                    return ParseConstant();
                case TokenType.BOOLEAN:
                    return ParseConstant();
                case TokenType.ERROR:
                    return ParseConstant();
                case TokenType.IDENTIFIER:
                    // Could be function call or cell reference with sheet name
                    // Try to parse as function call first (check if next token is '(')
                    // We'll use a simple approach: save state and try parsing function call
                    return TryParseFunctionCallOrReference();
                case TokenType.CELL:
                    return ParseReference();
                case TokenType.LEFT_BRACE:
                    return ParseArrayConstant();
                case TokenType.LEFT_PAREN:
                    Eat(TokenType.LEFT_PAREN);
                    AstNode expr = ParseExpr();
                    Eat(TokenType.RIGHT_PAREN);
                    return expr;
                default:
                    throw new InvalidOperationException($"Unexpected token {_currentToken.Type} at position {_currentToken.Position}");
            }
        }

        private AstNode TryParseFunctionCallOrReference()
        {
            // Save the identifier name
            string identifier = _currentToken.Value;
            Eat(TokenType.IDENTIFIER);

            // Check if next token is '!' (sheet reference) or '(' (function call)
            if (_currentToken.Type == TokenType.EXCLAMATION)
            {
                // Sheet reference: IDENTIFIER '!' CELL
                Eat(TokenType.EXCLAMATION);
                string cellRef;
                if (_currentToken.Type == TokenType.CELL)
                {
                    cellRef = _currentToken.Value;
                    Eat(TokenType.CELL);
                }
                else if (_currentToken.Type == TokenType.IDENTIFIER && IsCellReferencePattern(_currentToken.Value))
                {
                    cellRef = _currentToken.Value;
                    Eat(TokenType.IDENTIFIER);
                }
                else
                {
                    throw new InvalidOperationException($"Expected cell reference after sheet name, got {_currentToken.Type}");
                }

                string fullRef = $"{identifier}!{cellRef}";

                // Check for range
                if (_currentToken.Type == TokenType.COLON)
                {
                    Eat(TokenType.COLON);
                    string endRef;
                    if (_currentToken.Type == TokenType.CELL)
                    {
                        endRef = _currentToken.Value;
                        Eat(TokenType.CELL);
                    }
                    else if (_currentToken.Type == TokenType.IDENTIFIER && IsCellReferencePattern(_currentToken.Value))
                    {
                        endRef = _currentToken.Value;
                        Eat(TokenType.IDENTIFIER);
                    }
                    else
                    {
                        throw new InvalidOperationException($"Expected cell reference, got {_currentToken.Type}");
                    }
                    return new RangeReferenceNode(fullRef, endRef);
                }

                return new CellReferenceNode(fullRef);
            }
            else if (_currentToken.Type == TokenType.LEFT_PAREN)
            {
                // Function call: IDENTIFIER '(' ... ')'
                Eat(TokenType.LEFT_PAREN);
                var args = new List<AstNode>();
                if (_currentToken.Type != TokenType.RIGHT_PAREN)
                {
                    args.Add(ParseExpr());
                    while (_currentToken.Type == TokenType.COMMA)
                    {
                        Eat(TokenType.COMMA);
                        args.Add(ParseExpr());
                    }
                }
                Eat(TokenType.RIGHT_PAREN);
                return new FunctionCallNode(identifier, args);
            }
            else if (IsCellReferencePattern(identifier))
            {
                // It's a cell reference without sheet name
                string cellRef = identifier;

                // Check for range
                if (_currentToken.Type == TokenType.COLON)
                {
                    Eat(TokenType.COLON);
                    string endRef;
                    if (_currentToken.Type == TokenType.CELL)
                    {
                        endRef = _currentToken.Value;
                        Eat(TokenType.CELL);
                    }
                    else if (_currentToken.Type == TokenType.IDENTIFIER && IsCellReferencePattern(_currentToken.Value))
                    {
                        endRef = _currentToken.Value;
                        Eat(TokenType.IDENTIFIER);
                    }
                    else
                    {
                        throw new InvalidOperationException($"Expected cell reference, got {_currentToken.Type}");
                    }
                    return new RangeReferenceNode(cellRef, endRef);
                }

                return new CellReferenceNode(cellRef);
            }
            else
            {
                // Unknown identifier - treat as error or cell reference
                throw new InvalidOperationException($"Unexpected identifier: {identifier}");
            }
        }

        private AstNode ParseConstant()
        {
            switch (_currentToken.Type)
            {
                case TokenType.NUMBER:
                    var numToken = _currentToken;
                    Eat(TokenType.NUMBER);
                    return new NumberNode(numToken.Value);
                case TokenType.STRING:
                    var strToken = _currentToken;
                    Eat(TokenType.STRING);
                    return new StringNode(strToken.Value);
                case TokenType.BOOLEAN:
                    var boolToken = _currentToken;
                    Eat(TokenType.BOOLEAN);
                    return new BooleanNode(boolToken.Value.Equals("TRUE", StringComparison.OrdinalIgnoreCase));
                case TokenType.ERROR:
                    var errorToken = _currentToken;
                    Eat(TokenType.ERROR);
                    return new ErrorNode(errorToken.Value);
                default:
                    throw new InvalidOperationException($"Expected constant, got {_currentToken.Type}");
            }
        }


        // reference: cell_reference | range_reference
        // cell_reference: (IDENTIFIER '!')? CELL
        // range_reference: cell_reference ':' cell_reference
        private AstNode ParseReference()
        {
            // This method is called when we encounter a CELL token directly
            // (not from TryParseFunctionCallOrReference)
            string cellRef = _currentToken.Value;
            Eat(TokenType.CELL);

            // Check for range
            if (_currentToken.Type == TokenType.COLON)
            {
                Eat(TokenType.COLON);
                string endRef;
                if (_currentToken.Type == TokenType.CELL)
                {
                    endRef = _currentToken.Value;
                    Eat(TokenType.CELL);
                }
                else if (_currentToken.Type == TokenType.IDENTIFIER && IsCellReferencePattern(_currentToken.Value))
                {
                    endRef = _currentToken.Value;
                    Eat(TokenType.IDENTIFIER);
                }
                else
                {
                    throw new InvalidOperationException($"Expected cell reference, got {_currentToken.Type}");
                }

                return new RangeReferenceNode(cellRef, endRef);
            }

            return new CellReferenceNode(cellRef);
        }

        // array_constant: '{' array_rows '}'
        // array_rows: array_row (';' array_row)*
        // array_row: expr (',' expr)*
        private AstNode ParseArrayConstant()
        {
            Eat(TokenType.LEFT_BRACE);
            var rows = new List<List<AstNode>>();

            // First row
            var row = new List<AstNode>();
            row.Add(ParseExpr());
            while (_currentToken.Type == TokenType.COMMA)
            {
                Eat(TokenType.COMMA);
                row.Add(ParseExpr());
            }
            rows.Add(row);

            // Additional rows
            while (_currentToken.Type == TokenType.SEMICOLON)
            {
                Eat(TokenType.SEMICOLON);
                row = new List<AstNode>();
                row.Add(ParseExpr());
                while (_currentToken.Type == TokenType.COMMA)
                {
                    Eat(TokenType.COMMA);
                    row.Add(ParseExpr());
                }
                rows.Add(row);
            }

            Eat(TokenType.RIGHT_BRACE);
            return new ArrayConstantNode(rows);
        }

        private bool IsCellReferencePattern(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length < 2) return false;

            int i = 0;
            if (value[i] == '$') i++;
            if (i >= value.Length || !char.IsLetter(value[i])) return false;
            while (i < value.Length && char.IsLetter(value[i])) i++;
            if (i < value.Length && value[i] == '$') i++;
            if (i >= value.Length || !char.IsDigit(value[i])) return false;
            while (i < value.Length && char.IsDigit(value[i])) i++;
            return i == value.Length;
        }
    }
}

