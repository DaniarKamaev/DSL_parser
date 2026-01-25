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
        _logger.LogInformation("Evaluating rule {RuleName} for transaction {TransactionId}", 
            rule.Name, transaction.Id);
        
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
                _logger.LogDebug("Rule {RuleId} is disabled", rule.Id);
                return result;
            }
            
            if (string.IsNullOrWhiteSpace(rule.DslExpression))
            {
                result.Description = "Выражение DSL пустое";
                _logger.LogWarning("Rule {RuleId} has empty DSL expression", rule.Id);
                return result;
            }
            
            _logger.LogDebug("Parsing DSL expression: {Expression}", rule.DslExpression);
            
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(rule.DslExpression);
            var parseResult = parser.Parse();
            
            if (!parseResult.IsValid)
            {
                var errorMessage = string.Join(", ", parseResult.Errors.Select(e => e.Message));
                result.Description = $"Ошибка в выражении DSL: {errorMessage}";
                _logger.LogWarning("Rule {RuleId} has invalid DSL: {Error}", rule.Id, errorMessage);
                return result;
            }
            
            if (parseResult.Expression == null)
            {
                result.Description = "Не удалось создать выражение из DSL";
                _logger.LogWarning("Rule {RuleId}: failed to create expression from DSL", rule.Id);
                return result;
            }
            
            var context = new TransactionContext
            {
                Transaction = transaction,
                User = user
            };
            
            _logger.LogDebug("Evaluating expression for transaction {TransactionId}", transaction.Id);
            var matched = parseResult.Expression.Evaluate(context);
            result.Matched = matched;
            
            result.Description = matched 
                ? $"Правило '{rule.Name}' сработало: {rule.DslExpression}"
                : $"Правило '{rule.Name}' не сработало: {rule.DslExpression}";
            
            _logger.LogInformation("Rule {RuleId} evaluated to {Matched} for transaction {TransactionId}", 
                rule.Id, matched, transaction.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error evaluating rule {RuleId}", rule.Id);
            result.Description = $"Ошибка при вычислении правила: {ex.Message}";
        }
        
        return result;
    }
}