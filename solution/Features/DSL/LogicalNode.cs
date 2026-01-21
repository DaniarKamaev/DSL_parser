using csharp.Features.DSL.DCLModels;

namespace csharp.Features.DSL;

public class LogicalNode : ExpressionNode
{
    public LogicalOperator Operator { get; set; }
    public List<ExpressionNode> Children { get; set; } = new();
    
    public override bool Evaluate(TransactionContext context)
    {
        return Operator switch
        {
            LogicalOperator.And => Children.All(c => c.Evaluate(context)),
            LogicalOperator.Or => Children.Any(c => c.Evaluate(context)),
            LogicalOperator.Not => !Children.First().Evaluate(context),
            _ => throw new NotSupportedException($"Operator {Operator} not supported")
        };
    }
}