using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.DTO.TransactionDto.Metadata;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.GetTransactionById;

public class GetTransactionByIdHandler : IRequestHandler<GetTransactionByIdRequest, TransactionDecisionDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly RuleEvaluator _ruleEvaluator;
    
    public GetTransactionByIdHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor,
        RuleEvaluator ruleEvaluator)
    {
        _db = db;
        _accessor = accessor;
        _ruleEvaluator = ruleEvaluator;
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
        
        if (currentUserRole == "USER" && transaction.UserId != currentUserId)
        {
            throw new ForbiddenException(
                message: "Недостаточно прав",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == transaction.UserId, cancellationToken);
        
        if (user == null)
        {
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/{request.Id}"
            );
        }
        
        var activeRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        var ruleResults = new List<FraudRuleEvaluationResultDto>();
        
        foreach (var rule in activeRules)
        {
            var savedResult = transaction.TransactionRuleResults?
                .FirstOrDefault(rr => rr.RuleId == rule.Id);
    
            if (savedResult != null)
            {
                ruleResults.Add(new FraudRuleEvaluationResultDto
                {
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    Priority = rule.Priority,
                    Enabled = rule.Enabled,
                    Matched = savedResult.Matched,
                    Description = savedResult.Description ?? $"Правило '{rule.Name}'"
                });
            }
            else
            {
                var evalResult = _ruleEvaluator.EvaluateRule(rule, transaction, user);
                ruleResults.Add(evalResult);
            }
        }
        
        return new TransactionDecisionDto
        {
            Transaction = MapToDto(transaction),
            RuleResults = ruleResults
        };
    }
    
    private TransactionDto MapToDto(csharp.Models.Transaction transaction)
    {
        TransactionMetadata? metadata = null;
    
        if (!string.IsNullOrEmpty(transaction.Metadata))
        {
            metadata = TransactionMetadata.FromJson(transaction.Metadata);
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
            Location = transaction.Latitude.HasValue && transaction.Longitude.HasValue
                ? new TransactionLocationDto
                {
                    Country = transaction.Country,
                    City = transaction.City,
                    Latitude = transaction.Latitude,
                    Longitude = transaction.Longitude
                }
                : null,
            IsFraud = transaction.IsFraud,
            Metadata = metadata,
            CreatedAt = transaction.CreatedAt ?? DateTime.UtcNow
        };
    }
}