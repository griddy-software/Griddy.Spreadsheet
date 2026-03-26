using System.Text;

namespace Griddy.CalcEngine
{
    /// <summary>
    /// Token types for the recursive descent parser
    /// </summary>
    internal enum TokenType
    {
        EOF,
        NUMBER,
        STRING,
        BOOLEAN,
        ERROR,
        IDENTIFIER,
        CELL,
        // Operators
        EQUAL,          // =
        NOT_EQUAL,      // <>
        LESS_EQUAL,     // <=
        GREATER_EQUAL,  // >=
        LESS,           // <
        GREATER,        // >
        AMPERSAND,      // &
        PLUS,           // +
        MINUS,          // -
        MULTIPLY,       // *
        DIVIDE,         // /
        POWER,          // ^
        PERCENT,        // %
        // Delimiters
        LEFT_PAREN,     // (
        RIGHT_PAREN,    // )
        LEFT_BRACE,     // {
        RIGHT_BRACE,    // }
        COMMA,          // ,
        SEMICOLON,      // ;
        COLON,          // :
        EXCLAMATION,    // !
    }

    /// <summary>
    /// Token structure
    /// </summary>
    internal class Token
    {
        public TokenType Type { get; }
        public string Value { get; }
        public int Position { get; }

        public Token(TokenType type, string value, int position)
        {
            Type = type;
            Value = value;
            Position = position;
        }

        public override string ToString() => $"{Type}({Value})";
    }

    /// <summary>
    /// Lexer for recursive descent parser
    /// </summary>
    internal class RecursiveDescentLexer
    {
        private readonly string _input;
        private int _position;
        private int _currentChar;

        public RecursiveDescentLexer(string input)
        {
            _input = input;
            _position = 0;
            _currentChar = _position < _input.Length ? _input[_position] : -1;
        }

        private void Advance()
        {
            _position++;
            _currentChar = _position < _input.Length ? _input[_position] : -1;
        }

        private void SkipWhitespace()
        {
            while (_currentChar != -1 && char.IsWhiteSpace((char)_currentChar))
            {
                Advance();
            }
        }

        public Token NextToken()
        {
            while (_currentChar != -1)
            {
                if (char.IsWhiteSpace((char)_currentChar))
                {
                    SkipWhitespace();
                    continue;
                }

                int startPos = _position;

                // Numbers
                if (char.IsDigit((char)_currentChar) || _currentChar == '.')
                {
                    return ReadNumber();
                }

                // Strings
                if (_currentChar == '"')
                {
                    return ReadString();
                }

                // Identifiers and keywords
                if (char.IsLetter((char)_currentChar) || _currentChar == '_')
                {
                    return ReadIdentifierOrKeyword();
                }

                // Operators and delimiters
                switch (_currentChar)
                {
                    case '=':
                        Advance();
                        return new Token(TokenType.EQUAL, "=", startPos);
                    case '<':
                        Advance();
                        if (_currentChar == '>')
                        {
                            Advance();
                            return new Token(TokenType.NOT_EQUAL, "<>", startPos);
                        }
                        if (_currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.LESS_EQUAL, "<=", startPos);
                        }
                        return new Token(TokenType.LESS, "<", startPos);
                    case '>':
                        Advance();
                        if (_currentChar == '=')
                        {
                            Advance();
                            return new Token(TokenType.GREATER_EQUAL, ">=", startPos);
                        }
                        return new Token(TokenType.GREATER, ">", startPos);
                    case '&':
                        Advance();
                        return new Token(TokenType.AMPERSAND, "&", startPos);
                    case '+':
                        Advance();
                        return new Token(TokenType.PLUS, "+", startPos);
                    case '-':
                        Advance();
                        return new Token(TokenType.MINUS, "-", startPos);
                    case '*':
                        Advance();
                        return new Token(TokenType.MULTIPLY, "*", startPos);
                    case '/':
                        Advance();
                        return new Token(TokenType.DIVIDE, "/", startPos);
                    case '^':
                        Advance();
                        return new Token(TokenType.POWER, "^", startPos);
                    case '%':
                        Advance();
                        return new Token(TokenType.PERCENT, "%", startPos);
                    case '(':
                        Advance();
                        return new Token(TokenType.LEFT_PAREN, "(", startPos);
                    case ')':
                        Advance();
                        return new Token(TokenType.RIGHT_PAREN, ")", startPos);
                    case '{':
                        Advance();
                        return new Token(TokenType.LEFT_BRACE, "{", startPos);
                    case '}':
                        Advance();
                        return new Token(TokenType.RIGHT_BRACE, "}", startPos);
                    case ',':
                        Advance();
                        return new Token(TokenType.COMMA, ",", startPos);
                    case ';':
                        Advance();
                        return new Token(TokenType.SEMICOLON, ";", startPos);
                    case ':':
                        Advance();
                        return new Token(TokenType.COLON, ":", startPos);
                    case '!':
                        Advance();
                        return new Token(TokenType.EXCLAMATION, "!", startPos);
                    case '$':
                        // Part of cell reference
                        return ReadCellReference();
                    default:
                        throw new InvalidOperationException($"Unexpected character: {(char)_currentChar} at position {_position}");
                }
            }

            return new Token(TokenType.EOF, "", _position);
        }

        private Token ReadNumber()
        {
            int startPos = _position;
            var sb = new StringBuilder();

            // Integer part
            while (_currentChar != -1 && char.IsDigit((char)_currentChar))
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            // Decimal part
            if (_currentChar == '.')
            {
                sb.Append((char)_currentChar);
                Advance();
                while (_currentChar != -1 && char.IsDigit((char)_currentChar))
                {
                    sb.Append((char)_currentChar);
                    Advance();
                }
            }

            // Scientific notation
            if (_currentChar == 'e' || _currentChar == 'E')
            {
                sb.Append((char)_currentChar);
                Advance();
                if (_currentChar == '+' || _currentChar == '-')
                {
                    sb.Append((char)_currentChar);
                    Advance();
                }
                while (_currentChar != -1 && char.IsDigit((char)_currentChar))
                {
                    sb.Append((char)_currentChar);
                    Advance();
                }
            }

            return new Token(TokenType.NUMBER, sb.ToString(), startPos);
        }

        private Token ReadString()
        {
            int startPos = _position;
            var sb = new StringBuilder();
            Advance(); // Skip opening quote

            while (_currentChar != -1)
            {
                if (_currentChar == '"')
                {
                    // Check if it's an escaped quote ("") or the closing quote
                    Advance();
                    if (_currentChar == '"')
                    {
                        // Escaped quote: ""
                        sb.Append('"');
                        Advance();
                    }
                    else
                    {
                        // Closing quote
                        break;
                    }
                }
                else
                {
                    sb.Append((char)_currentChar);
                    Advance();
                }
            }

            return new Token(TokenType.STRING, sb.ToString(), startPos);
        }

        private Token ReadIdentifierOrKeyword()
        {
            int startPos = _position;
            var sb = new StringBuilder();

            while (_currentChar != -1 && (char.IsLetterOrDigit((char)_currentChar) || _currentChar == '_'))
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            string value = sb.ToString();

            // Check for keywords
            if (value.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
            {
                return new Token(TokenType.BOOLEAN, "TRUE", startPos);
            }
            if (value.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
            {
                return new Token(TokenType.BOOLEAN, "FALSE", startPos);
            }

            // Check for error values
            string upperValue = value.ToUpper();
            if (upperValue == FormulaError.NULL || upperValue == FormulaError.DIV0 || upperValue == FormulaError.VALUE ||
                upperValue == FormulaError.REF || upperValue == FormulaError.NAME || upperValue == FormulaError.NUM || upperValue == FormulaError.NA)
            {
                return new Token(TokenType.ERROR, value, startPos);
            }

            // Check if it's a cell reference pattern (e.g., A1, B2, etc.)
            if (IsCellReferencePattern(value))
            {
                return new Token(TokenType.CELL, value, startPos);
            }

            return new Token(TokenType.IDENTIFIER, value, startPos);
        }

        private Token ReadCellReference()
        {
            int startPos = _position;
            var sb = new StringBuilder();

            // Optional leading $
            if (_currentChar == '$')
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            // Column letters
            while (_currentChar != -1 && char.IsLetter((char)_currentChar))
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            // Optional $ before row number
            if (_currentChar == '$')
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            // Row number
            while (_currentChar != -1 && char.IsDigit((char)_currentChar))
            {
                sb.Append((char)_currentChar);
                Advance();
            }

            return new Token(TokenType.CELL, sb.ToString(), startPos);
        }

        private bool IsCellReferencePattern(string value)
        {
            // Simple pattern: starts with letters, followed by digits
            if (value.Length < 2) return false;
            
            int i = 0;
            // Skip optional $
            if (value[i] == '$') i++;
            
            // Column letters
            if (i >= value.Length || !char.IsLetter(value[i])) return false;
            while (i < value.Length && char.IsLetter(value[i])) i++;
            
            // Optional $ before row
            if (i < value.Length && value[i] == '$') i++;
            
            // Row digits
            if (i >= value.Length || !char.IsDigit(value[i])) return false;
            while (i < value.Length && char.IsDigit(value[i])) i++;
            
            return i == value.Length;
        }
    }
}

