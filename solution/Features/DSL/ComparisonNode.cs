using csharp.Features.DSL.DCLModels;

namespace csharp.Features.DSL;

public class ComparisonNode : ExpressionNode
{
    public Field Field { get; set; }
    public Operator Operator { get; set; }
    public Value Value { get; set; }
    
    public override bool Evaluate(TransactionContext context)
    {
        var fieldValue = context.GetFieldValue(Field);
        return Operator.Evaluate(fieldValue, Value);
    }
}