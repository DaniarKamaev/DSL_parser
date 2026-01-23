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
            Description = "Ошибка при вычислении правила"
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
                result.Description = $"Невалидное выражение DSL: {string.Join("; ", parseResult.Errors.Select(e => e.Message))}";
                return result;
            }
            
            var context = new TransactionContext
            {
                Transaction = transaction,
                User = user
            };
            
            var matched = parseResult.Expression.Evaluate(context);
            result.Matched = matched;
            
            result.Description = GenerateDescription(rule, matched, parseResult.Errors);
        }
        catch (Exception ex)
        {
            result.Description = $"Ошибка вычисления: {ex.Message}";
        }
        
        return result;
    }
    
    private string GenerateDescription(FraudRule rule, bool matched, List<DslError> errors)
    {
        if (errors.Any())
        {
            return $"Правило '{rule.Name}' имеет ошибки DSL: {string.Join(", ", errors.Select(e => e.Message))}";
        }
        
        if (matched)
        {
            return $"Правило '{rule.Name}' сработало. Выражение: {rule.DslExpression}";
        }
        else
        {
            return $"Правило '{rule.Name}' не сработало. Выражение: {rule.DslExpression}";
        }
    }
}