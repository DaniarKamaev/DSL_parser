using System.Text.Json;
using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace csharp.Features.Transactions.GetTransactionById;

public class GetTransactionByIdHandler : IRequestHandler<GetTransactionByIdRequest, TransactionDecisionDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly ILogger<GetTransactionByIdHandler> _logger;
    
    public GetTransactionByIdHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor,
        ILogger<GetTransactionByIdHandler> logger)
    {
        _db = db;
        _accessor = accessor;
        _logger = logger;
    }
    
    public async Task<TransactionDecisionDto> Handle(GetTransactionByIdRequest request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Обработка запроса GetTransactionById для ID: {TransactionId}", request.Id);
        
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        _logger.LogDebug("Текущий пользователь: ID={UserId}, Role={UserRole}", currentUserId, currentUserRole);
        
        var transaction = await _db.Transactions
            .Include(t => t.TransactionRuleResults)
                .ThenInclude(rr => rr.Rule)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        
        if (transaction == null)
        {
            _logger.LogWarning("Транзакция не найдена: {TransactionId}", request.Id);
            throw new NotFoundException(
                message: "Транзакция не найдена",
                code: "NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        _logger.LogDebug("Транзакция найдена: ID={TransactionId}, UserId={UserId}, Status={Status}, IsFraud={IsFraud}", 
            transaction.Id, transaction.UserId, transaction.Status, transaction.IsFraud);
        
        if (currentUserRole == "USER" && transaction.UserId != currentUserId)
        {
            _logger.LogWarning("USER пытается получить чужую транзакцию. UserId={UserId}, TransactionUserId={TransactionUserId}", 
                currentUserId, transaction.UserId);
            throw new ForbiddenException(
                message: "Недостаточно прав",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        _logger.LogDebug("Права доступа проверены. Пользователь имеет доступ к транзакции.");
        
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == transaction.UserId, cancellationToken);
        
        if (user == null)
        {
            _logger.LogError("Пользователь транзакции не найден: {UserId}", transaction.UserId);
        }
        
        var savedRuleResults = transaction.TransactionRuleResults
            .Where(rr => rr.Rule != null)
            .ToList();
        
        _logger.LogDebug("Найдено сохраненных результатов правил: {Count}", savedRuleResults.Count);
        
        var ruleResults = savedRuleResults
            .OrderBy(rr => rr.Rule!.Priority)
            .ThenBy(rr => rr.Rule!.Id)
            .Select(rr => new FraudRuleEvaluationResultDto
            {
                RuleId = rr.RuleId,
                RuleName = rr.Rule!.Name,
                Priority = rr.Rule.Priority,
                Enabled = rr.Rule.Enabled,
                Matched = rr.Matched,
                Description = !string.IsNullOrWhiteSpace(rr.Description) 
                    ? rr.Description 
                    : $"Правило '{rr.Rule.Name}' " + 
                      (rr.Matched ? "сработало" : "не сработало")
            })
            .ToList();
        
        _logger.LogInformation("Сформировано {Count} результатов правил для транзакции {TransactionId}", 
            ruleResults.Count, transaction.Id);
        
        for (int i = 0; i < ruleResults.Count; i++)
        {
            var result = ruleResults[i];
            _logger.LogDebug("Правило [{Index}]: ID={RuleId}, Name={RuleName}, Priority={Priority}, Matched={Matched}", 
                i, result.RuleId, result.RuleName, result.Priority, result.Matched);
        }
        
        var allActiveRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        _logger.LogDebug("Всего активных правил в системе: {Count}", allActiveRules.Count);
        
        foreach (var rule in allActiveRules)
        {
            var existingResult = ruleResults.FirstOrDefault(r => r.RuleId == rule.Id);
            if (existingResult == null)
            {
                _logger.LogWarning("Правило {RuleId} отсутствует в сохраненных результатах транзакции {TransactionId}. Добавляем с matched=false", 
                    rule.Id, transaction.Id);
                
                ruleResults.Add(new FraudRuleEvaluationResultDto
                {
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    Priority = rule.Priority,
                    Enabled = rule.Enabled,
                    Matched = false,
                    Description = $"Правило '{rule.Name}' не применялось при создании транзакции"
                });
            }
        }
        
        ruleResults = ruleResults
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.RuleId)
            .ToList();
        
        var transactionDto = MapToDto(transaction);
        
        _logger.LogInformation("GetTransactionById успешно обработан для {TransactionId}. Возвращаем {RuleCount} результатов правил", 
            transaction.Id, ruleResults.Count);
        
        return new TransactionDecisionDto
        {
            Transaction = transactionDto,
            RuleResults = ruleResults
        };
    }
    
    private TransactionDto MapToDto(csharp.Models.Transaction transaction)
    {
        object? metadata = null;
        
        if (!string.IsNullOrEmpty(transaction.Metadata))
        {
            try
            {
                _logger.LogDebug("Десериализация метаданных для транзакции {TransactionId}: {Metadata}", 
                    transaction.Id, transaction.Metadata);
                metadata = JsonSerializer.Deserialize<object>(transaction.Metadata);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Ошибка десериализации метаданных для транзакции {TransactionId}", transaction.Id);
                metadata = null;
            }
        }
        
        TransactionLocationDto? location = null;
        if (!string.IsNullOrEmpty(transaction.Country) || 
            !string.IsNullOrEmpty(transaction.City) ||
            transaction.Latitude.HasValue || 
            transaction.Longitude.HasValue)
        {
            location = new TransactionLocationDto
            {
                Country = transaction.Country,
                City = transaction.City,
                Latitude = transaction.Latitude,
                Longitude = transaction.Longitude
            };
        }
        
        var transactionDto = new TransactionDto
        {
            Id = transaction.Id,
            UserId = transaction.UserId,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Status = transaction.Status,
            MerchantId = transaction.MerchantId,
            MerchantCategoryCode = transaction.MerchantCategoryCode,
            Timestamp = transaction.TransactionTimestamp,
            IpAddress = transaction.IpAddress,
            DeviceId = transaction.DeviceId,
            Channel = transaction.Channel,
            Location = location,
            IsFraud = transaction.IsFraud,
            Metadata = metadata,
            CreatedAt = transaction.CreatedAt ?? DateTime.UtcNow
        };
        
        _logger.LogDebug("Маппинг транзакции {TransactionId} завершен. Status={Status}, IsFraud={IsFraud}", 
            transaction.Id, transactionDto.Status, transactionDto.IsFraud);
        
        return transactionDto;
    }
}