using csharp.Exceptions;
using csharp.Features.DSL.DCLModels;
using csharp.Features.DTO.DslDto;

namespace csharp.Features.DSL;

public class DslParser
{
    private readonly string _input;
    private int _position;
    private readonly List<DslError> _errors = new();
    
    public DslParser(string input)
    {
        _input = input;
    }
    
    public ParseResult Parse()
    {
        try
        {
            SkipWhitespace();
            var expression = ParseExpression();
            SkipWhitespace();
        
            if (_position < _input.Length)
            {
                var near = GetNearText();
                _errors.Add(new DslError
                {
                    Code = "DSL_PARSE_ERROR",
                    Message = "Неожиданный конец выражения",
                    Position = _position,
                    Near = near
                });
            }
        
            return new ParseResult
            {
                Expression = expression,
                Errors = _errors,
                IsValid = _errors.Count == 0,
                NormalizedExpression = NormalizeExpression(expression)
            };
        }
        catch (ParseException ex)
        {
            _errors.Add(new DslError
            {
                Code = "DSL_PARSE_ERROR",
                Message = ex.Message,
                Position = ex.Position,
                Near = ex.Near
            });
            return new ParseResult { Errors = _errors, IsValid = false };
        }
    }
    
    private ExpressionNode ParseExpression()
    {
        var left = ParseTerm();
    
        SkipWhitespace();
    
        while (MatchToken("OR", StringComparison.OrdinalIgnoreCase))
        {
            SkipWhitespace();
            var right = ParseTerm();
            left = new LogicalNode
            {
                Operator = LogicalOperator.Or,
                Children = new List<ExpressionNode> { left, right }
            };
            SkipWhitespace();
        }
    
        return left;
    }
    
    private ExpressionNode ParseTerm()
    {
        var left = ParseFactor();
    
        SkipWhitespace();
    
        while (MatchToken("AND", StringComparison.OrdinalIgnoreCase))
        {
            SkipWhitespace();
            var right = ParseFactor();
            left = new LogicalNode
            {
                Operator = LogicalOperator.And,
                Children = new List<ExpressionNode> { left, right }
            };
            SkipWhitespace();
        }
    
        return left;
    }
    
    private ExpressionNode ParseFactor()
    {
        SkipWhitespace();
    
        if (MatchToken("NOT", StringComparison.OrdinalIgnoreCase))
        {
            SkipWhitespace();
            var child = ParseFactor();
            return new LogicalNode
            {
                Operator = LogicalOperator.Not,
                Children = new List<ExpressionNode> { child }
            };
        }
    
        if (Peek() == '(')
        {
            Expect('(');
            SkipWhitespace();
            var expression = ParseExpression();
            SkipWhitespace();
            Expect(')');
            SkipWhitespace();
            return expression;
        }
    
        return ParseComparison();
    }
    
    private ComparisonNode ParseComparison()
    {
        Console.WriteLine($"DEBUG ParseComparison: START at position {_position}");
    
        var field = ParseField();
        Console.WriteLine($"DEBUG ParseComparison: field={field} at position {_position}");
    
        SkipWhitespace();
        Console.WriteLine($"DEBUG ParseComparison: after field whitespace, position={_position}");
    
        var op = ParseOperator();
        Console.WriteLine($"DEBUG ParseComparison: operator={op} at position {_position}");
    
        SkipWhitespace();
        Console.WriteLine($"DEBUG ParseComparison: before value, position={_position}");
    
        var value = ParseValue();
        Console.WriteLine($"DEBUG ParseComparison: value={value} at position {_position}");
    
        SkipWhitespace();
        Console.WriteLine($"DEBUG ParseComparison: END at position {_position}");
    
        return new ComparisonNode
        {
            Field = field,
            Operator = op,
            Value = value
        };
    }
    
    private Field ParseField()
    {
        var start = _position;
        var token = ReadIdentifier();
    
        Console.WriteLine($"DEBUG ParseField: token='{token}', position={start}");
    
        if (string.IsNullOrEmpty(token))
            throw new ParseException("Ожидалось имя поля", start, GetNearText());
    
        var normalizedToken = token.ToLowerInvariant();
        Console.WriteLine($"DEBUG ParseField: normalizedToken='{normalizedToken}'");
    
        try
        {
            var field = normalizedToken switch
            {
                "amount" => Field.Amount,
                "currency" => Field.Currency,
                "merchantid" => Field.MerchantId,
                "merchant.id" => Field.MerchantId,
                "ipaddress" => Field.IpAddress,
                "ip.address" => Field.IpAddress,
                "deviceid" => Field.DeviceId,
                "device.id" => Field.DeviceId,
                "user.age" => Field.UserAge,
                "user.region" => Field.UserRegion,
                "userage" => Field.UserAge,
                "userregion" => Field.UserRegion,
                _ => throw new ParseException($"Неизвестное поле: {token}", start, GetNearText())
            };
        
            return field;
        }
        catch (ParseException ex)
        {
            throw;
        }
    }
    
    private Operator ParseOperator()
    {
        var start = _position;
        var token = ReadOperator();
    
        if (string.IsNullOrEmpty(token))
            throw new ParseException("Ожидался оператор сравнения", start, GetNearText());
    
        var op = token switch
        {
            ">" => Operator.GreaterThan,
            ">=" => Operator.GreaterThanOrEqual,
            "<" => Operator.LessThan,
            "<=" => Operator.LessThanOrEqual,
            "=" => Operator.Equal,
            "!=" => Operator.NotEqual,
            _ => throw new ParseException($"Неизвестный оператор: {token}", start, GetNearText())
        };
    
        return op;
    }
    
    private Value ParseValue()
    {
        SkipWhitespace();
    
        if (Peek() == '\'')
        {
            Expect('\'');
            var str = ReadUntil(ch => ch == '\'');
            Expect('\'');
            SkipWhitespace();
            return new StringValue(str);
        }
        else
        {
            var numberStr = ReadNumber();
        
            if (decimal.TryParse(numberStr, out var number))
            {
                SkipWhitespace();
                return new NumberValue(number);
            }
        
            throw new ParseException($"Ожидалось число: {numberStr}", _position, GetNearText());
        }
    }
    
    private bool MatchToken(string token, StringComparison comparison)
    {
        if (_position + token.Length > _input.Length)
        {
            return false;
        }
        
        var substr = _input.Substring(_position, token.Length);
    
        if (!substr.Equals(token, comparison))
            return false;
        
        if (_position + token.Length < _input.Length)
        {
            var nextChar = _input[_position + token.Length];
            if (char.IsLetterOrDigit(nextChar))
                return false;
        }
    
        _position += token.Length;
        return true;
    }
    
    private void Expect(char expected)
    {
        if (Peek() != expected)
            throw new ParseException($"Ожидался символ '{expected}'", _position, GetNearText());
        _position++;
    }
    
    private char Peek() => _position < _input.Length ? _input[_position] : '\0';
    
    private void SkipWhitespace()
    {
        while (_position < _input.Length && char.IsWhiteSpace(_input[_position]))
            _position++;
    }
    
    private string GetNearText(int length = 10)
    {
        var start = Math.Max(0, _position - length);
        var end = Math.Min(_input.Length, _position + length);
        return _input.Substring(start, end - start);
    }
    
    private string ReadIdentifier()
    {
        var start = _position;
    
        while (_position < _input.Length)
        {
            var c = _input[_position];
        
            if (char.IsLetterOrDigit(c) || c == '.')
            {
                _position++;
            }
            else
            {
                break;
            }
        }
    
        var result = _input.Substring(start, _position - start);
    
        if (result.StartsWith(".") || result.EndsWith(".") || result.Contains(".."))
        {
            _position = start;
            return string.Empty;
        }
    
        return result;
    }
    
    private string ReadUntil(Func<char, bool> stopCondition)
    {
        var start = _position;
        while (_position < _input.Length && !stopCondition(_input[_position]))
        {
            _position++;
        }
    
        return _input.Substring(start, _position - start);
    }

    private string ReadNumber()
    {
        var start = _position;
        bool hasDecimalPoint = false;
        
        while (_position < _input.Length)
        {
            var current = _input[_position];
            if (char.IsDigit(current))
            {
                _position++;
            }
            else if (current == '.' && !hasDecimalPoint)
            {
                hasDecimalPoint = true;
                _position++;
            }
            else
            {
                break;
            }
        }
        
        return _input.Substring(start, _position - start);
    }

    private string ReadOperator()
    {
        var start = _position;
    
        if (_position >= _input.Length)
            return string.Empty;
    
        char current = _input[_position];
        char? next = _position + 1 < _input.Length ? _input[_position + 1] : null;
    
        if (current == '>' && next == '=')
        {
            _position += 2;
            return ">=";
        }
        else if (current == '<' && next == '=')
        {
            _position += 2;
            return "<=";
        }
        else if (current == '!' && next == '=')
        {
            _position += 2;
            return "!=";
        }
        else if (current == '>' || current == '<' || current == '=')
        {
            _position += 1;
            return current.ToString();
        }
    
        return string.Empty;
    }
    
    private string NormalizeExpression(ExpressionNode node)
    {
        return _input.Trim();
    }
}