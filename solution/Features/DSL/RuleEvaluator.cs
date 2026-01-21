// RuleEvaluator.cs
using csharp.Models;
using csharp.Features.DTO;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;

namespace csharp.Features.DSL;

public class RuleEvaluator
{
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
            
            var parser = new DslParser(rule.DslExpression);
            var parseResult = parser.Parse();
            
            if (!parseResult.IsValid)
            {
                result.Description = "Невалидное выражение DSL";
                return result;
            }
            
            var context = new TransactionContext
            {
                Transaction = transaction,
                User = user
            };
            
            var matched = parseResult.Expression!.Evaluate(context);
            result.Matched = matched;
            
            result.Description = GenerateDescription(rule, matched, context);
        }
        catch (Exception ex)
        {
            result.Description = $"Ошибка вычисления: {ex.Message}";
        }
        
        return result;
    }
    
    private string GenerateDescription(FraudRule rule, bool matched, TransactionContext context)
    {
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