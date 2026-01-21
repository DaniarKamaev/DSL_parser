namespace csharp.Features.DSL.DCLModels;

public static class OperatorExtensions
{
    public static bool Evaluate(this Operator op, object? fieldValue, Value comparisonValue)
    {
        if (fieldValue == null)
        {
            return false;
        }
        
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
    
    private static bool AreEqual(object fieldValue, Value comparisonValue)
    {
        return comparisonValue switch
        {
            NumberValue numberVal => fieldValue is decimal decimalVal && decimalVal == numberVal.Value,
            StringValue stringVal => fieldValue?.ToString() == stringVal.Value,
            _ => false
        };
    }
    
    private static int Compare(object fieldValue, Value comparisonValue)
    {
        if (fieldValue is decimal decimalVal && comparisonValue is NumberValue numberVal)
        {
            return decimal.Compare(decimalVal, numberVal.Value);
        }
        
        if (fieldValue is string stringVal && comparisonValue is StringValue strVal)
        {
            return string.Compare(stringVal, strVal.Value, StringComparison.Ordinal);
        }
        
        throw new InvalidOperationException($"Cannot compare {fieldValue?.GetType().Name} with {comparisonValue.GetType().Name}");
    }
}