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
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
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
        
        if (currentUserRole == "USER" && transaction.UserId != currentUserId)
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для просмотра данной транзакции",
                code: "FORBIDDEN",
                traceId:  Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        var allActiveRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        var savedRuleResults = transaction.TransactionRuleResults
            .Where(rr => rr.Rule != null)
            .ToList();
        
        var ruleResults = new List<FraudRuleEvaluationResultDto>();
        
        foreach (var rule in allActiveRules)
        {
            var savedResult = savedRuleResults.FirstOrDefault(rr => rr.RuleId == rule.Id);
            
            if (savedResult != null)
            {
                ruleResults.Add(new FraudRuleEvaluationResultDto
                {
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    Priority = rule.Priority,
                    Enabled = rule.Enabled,
                    Matched = savedResult.Matched,
                    Description = !string.IsNullOrWhiteSpace(savedResult.Description) 
                        ? savedResult.Description 
                        : $"Правило '{rule.Name}' " + 
                          (savedResult.Matched ? "сработало" : "не сработало")
                });
            }
            else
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
        
        var transactionDto = MapToDto(transaction);
        
        return new TransactionDecisionDto
        {
            Transaction = transactionDto,
            RuleResults = ruleResults
        };
    }
    
    private TransactionDto MapToDto(csharp.Models.Transaction transaction)
    {
        object? metadata = new object();
        
        if (!string.IsNullOrEmpty(transaction.Metadata))
        {
            try
            {
                metadata = JsonSerializer.Deserialize<object>(transaction.Metadata) ?? new object();
            }
            catch (JsonException)
            {
                metadata = new object();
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
            Status = transaction.Status.ToUpper(),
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