using System.Text.Json;
using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactionById;

public class GetTransactionByIdHandler : IRequestHandler<GetTransactionByIdRequest, TransactionDecisionDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetTransactionByIdHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<TransactionDecisionDto> Handle(GetTransactionByIdRequest request, CancellationToken cancellationToken)
    {
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        var transaction = await _db.Transactions
            .Include(t => t.TransactionRuleResults)
                .ThenInclude(rr => rr.Rule)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        
        if (transaction == null)
        {
            throw new NotFoundException(
                message: "Транзакция не найдена",
                code: "NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        // Проверяем права доступа
        if (currentUserRole == "USER" && transaction.UserId != currentUserId)
        {
            throw new ForbiddenException(
                message: "Недостаточно прав",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        var ruleResults = transaction.TransactionRuleResults
            .Where(rr => rr.Rule != null)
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
        
        var allActiveRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        foreach (var rule in allActiveRules)
        {
            var existingResult = ruleResults.FirstOrDefault(r => r.RuleId == rule.Id);
            if (existingResult == null)
            {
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
        
        return new TransactionDecisionDto
        {
            Transaction = MapToDto(transaction),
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
                metadata = JsonSerializer.Deserialize<object>(transaction.Metadata);
            }
            catch (JsonException)
            {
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
        
        return new TransactionDto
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
    }
}