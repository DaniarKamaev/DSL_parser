using Microsoft.Extensions.Logging;

namespace csharp.Features.DSL.DCLModels;

public static class OperatorExtensions
{
    private static ILogger _logger;
    
    public static void SetLogger(ILogger logger)
    {
        _logger = logger;
    }
    
    public static bool Evaluate(this Operator op, object? fieldValue, Value comparisonValue)
    {
        if (fieldValue == null || (fieldValue is string str && string.IsNullOrEmpty(str)))
        {
            return false;
        }
    
        try
        {
            var result = op switch
            {
                Operator.Equal => AreEqual(fieldValue, comparisonValue),
                Operator.NotEqual => !AreEqual(fieldValue, comparisonValue),
                Operator.GreaterThan => Compare(fieldValue, comparisonValue) > 0,
                Operator.GreaterThanOrEqual => Compare(fieldValue, comparisonValue) >= 0,
                Operator.LessThan => Compare(fieldValue, comparisonValue) < 0,
                Operator.LessThanOrEqual => Compare(fieldValue, comparisonValue) <= 0,
                _ => throw new NotSupportedException($"Operator {op} not supported")
            };
        
            return result;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    private static bool AreEqual(object fieldValue, Value comparisonValue)
    {
        if (comparisonValue is NumberValue numberVal)
        {
            if (TryGetDecimal(fieldValue, out var decimalVal))
            {
                var result = decimalVal == numberVal.Value;
                return result;
            }
            return false;
        }
        
        if (comparisonValue is StringValue stringVal)
        {
            var result = fieldValue?.ToString() == stringVal.Value;
            return result;
        }
        return false;
    }
    
    private static int Compare(object fieldValue, Value comparisonValue)
    {
        if (TryGetDecimal(fieldValue, out var decimalVal) && comparisonValue is NumberValue numberVal)
        {
            var result = decimal.Compare(decimalVal, numberVal.Value);
            return result;
        }
        
        if (fieldValue is string stringVal && comparisonValue is StringValue strVal)
        {
            var result = string.Compare(stringVal, strVal.Value, StringComparison.Ordinal);
            return result;
        }
        
        throw new InvalidOperationException($"Cannot compare {fieldValue?.GetType().Name} with {comparisonValue.GetType().Name}");
    }
    
    private static bool TryGetDecimal(object value, out decimal result)
    {
        try
        {
            switch (value)
            {
                case decimal d:
                    result = d;
                    return true;
                case int i:
                    result = i;
                    return true;
                case long l:
                    result = l;
                    return true;
                case double dbl:
                    result = (decimal)dbl;
                    return true;
                case float f:
                    result = (decimal)f;
                    return true;
                case short s:
                    result = s;
                    return true;
                case byte b:
                    result = b;
                    return true;
                default:
                    result = Convert.ToDecimal(value);
                    return true;
            }
        }
        catch
        {
            result = 0;
            return false;
        }
    }
}