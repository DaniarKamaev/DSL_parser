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
        if (fieldValue == null)
        {
            return false;
        }
        
        try
        {
            return op switch
            {
                Operator.Equal => AreEqual(fieldValue, comparisonValue),
                Operator.NotEqual => !AreEqual(fieldValue, comparisonValue),
                Operator.GreaterThan => Compare(fieldValue, comparisonValue) > 0,
                Operator.GreaterThanOrEqual => Compare(fieldValue, comparisonValue) >= 0,
                Operator.LessThan => Compare(fieldValue, comparisonValue) < 0,
                Operator.LessThanOrEqual => Compare(fieldValue, comparisonValue) <= 0,
                _ => throw new NotSupportedException($"Operator {op} not supported")
            };
        }
        catch (Exception ex)
        {
            // Логируйте ошибку для отладки
            _logger?.LogError(ex, "Error evaluating operator {Operator}", op);
            return false;
        }
    }
    
    private static bool AreEqual(object fieldValue, Value comparisonValue)
    {
        if (comparisonValue is NumberValue numberVal)
        {
            return TryGetDecimal(fieldValue, out var decimalVal) && decimalVal == numberVal.Value;
        }
        
        if (comparisonValue is StringValue stringVal)
        {
            return string.Equals(fieldValue?.ToString(), stringVal.Value, StringComparison.Ordinal);
        }
        
        return false;
    }
    
    private static int Compare(object fieldValue, Value comparisonValue)
    {
        if (TryGetDecimal(fieldValue, out var decimalVal) && comparisonValue is NumberValue numberVal)
        {
            return decimalVal.CompareTo(numberVal.Value);
        }
        
        if (fieldValue is string stringVal && comparisonValue is StringValue strVal)
        {
            return string.Compare(stringVal, strVal.Value, StringComparison.Ordinal);
        }
        
        throw new InvalidOperationException($"Cannot compare {fieldValue?.GetType().Name} with {comparisonValue.GetType().Name}");
    }
    
    private static bool TryGetDecimal(object value, out decimal result)
    {
        try
        {
            result = Convert.ToDecimal(value);
            return true;
        }
        catch
        {
            result = 0;
            return false;
        }
    }
}