namespace csharp.Features.DSL;

public abstract class ExpressionNode
{
    public abstract bool Evaluate(TransactionContext context);
}