using csharp.Features.DTO.DslDto;
using csharp.Models;
using csharp.Features.DTO.FraudRuleDto;
using Microsoft.Extensions.Logging;

namespace csharp.Features.DSL;

public class RuleEvaluator
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RuleEvaluator> _logger;
    
    public RuleEvaluator(IServiceProvider serviceProvider, ILogger<RuleEvaluator> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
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
            Description = $"Правило '{rule.Name}' не сработало"
        };
        
        try
        {
            if (!rule.Enabled)
            {
                result.Description = "Правило отключено";
                return result;
            }
            
            if (string.IsNullOrWhiteSpace(rule.DslExpression))
            {
                result.Description = "Выражение DSL пустое";
                return result;
            }
            
            var parser = new DslParser(rule.DslExpression);
            var parseResult = parser.Parse();
            
            if (!parseResult.IsValid || parseResult.Expression == null)
            {
                var errorMessage = parseResult.Errors?.FirstOrDefault()?.Message ?? "Неизвестная ошибка";
                result.Description = $"Ошибка в выражении DSL: {errorMessage}";
                _logger.LogWarning("Rule {RuleId} has invalid DSL: {Error}", rule.Id, errorMessage);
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
                ? $"Правило '{rule.Name}' сработало: {rule.DslExpression}"
                : $"Правило '{rule.Name}' не сработало: {rule.DslExpression}";
        }
        catch (Exception ex)
        {
            result.Description = $"Ошибка при вычислении правила: {ex.Message}";
            result.Matched = false;
        }
        
        return result;
    }
}