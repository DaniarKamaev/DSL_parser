using csharp.Features.DTO.DslDto;
using csharp.Models;
using csharp.Features.DTO.FraudRuleDto;

namespace csharp.Features.DSL;

public class RuleEvaluator
{
    private readonly IServiceProvider _serviceProvider;
    
    public RuleEvaluator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public FraudRuleEvaluationResultDto EvaluateRule(
        FraudRule rule, 
        Transaction transaction, 
        Models.User user)
    {
        var result = new FraudRuleEvaluationResultDto
        {
            RuleId = rule.Id,
            RuleName = rule.Name,
            Priority = rule.Priority,
            Enabled = rule.Enabled,
            Matched = false,
            Description = $"{rule.DslExpression}, правило не сработало"
        };
        
        try
        {
            if (!rule.Enabled)
            {
                result.Description = "Правило отключено";
                return result;
            }
            
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(rule.DslExpression);
            var parseResult = parser.Parse();
            
            if (!parseResult.IsValid || parseResult.Expression == null)
            {
                result.Description = "Выражение содержит ошибки";
                return result;
            }
            
            var context = new TransactionContext
            {
                Transaction = transaction,
                User = user
            };
            
            var matched = parseResult.Expression.Evaluate(context);
            result.Matched = matched;
            
            result.Description = matched 
                ? $"{rule.DslExpression}, правило сработало"
                : $"{rule.DslExpression}, правило не сработало";
        }
        catch (Exception)
        {
            result.Description = "Ошибка при вычислении правила";
        }
        
        return result;
    }
}