using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.CreateTransactionBatch;

public class CreateTransactionBatchHandler : IRequestHandler<CreateTransactionBatchRequest, TransactionBatchResultDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly RuleEvaluator _ruleEvaluator;
    private readonly IServiceScopeFactory _scopeFactory;
    
    public CreateTransactionBatchHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor,
        RuleEvaluator ruleEvaluator,
        IServiceScopeFactory scopeFactory)
    {
        _db = db;
        _accessor = accessor;
        _ruleEvaluator = ruleEvaluator;
        _scopeFactory = scopeFactory;
    }
    
    public async Task<TransactionBatchResultDto> Handle(
        CreateTransactionBatchRequest request, 
        CancellationToken cancellationToken)
    {
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        var validationErrors = new List<FieldError>();
        
        if (request.Items == null || request.Items.Count == 0)
        {
            validationErrors.Add(new FieldError
            {
                Field = "items",
                Issue = "Массив items не может быть пустым"
            });
        }
        
        if (request.Items != null && request.Items.Count > 500)
        {
            validationErrors.Add(new FieldError
            {
                Field = "items",
                Issue = "Максимальный размер батча - 500 элементов"
            });
        }
        
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации запроса", validationErrors);
        }
        
        var results = new List<TransactionBatchResultItemDto>();
        
        for (int i = 0; i < request.Items.Count; i++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var scopedDb = scope.ServiceProvider.GetRequiredService<AntifraudContext>();
                
                var result = await ProcessSingleTransaction(
                    request.Items[i], 
                    i, 
                    currentUserId, 
                    currentUserRole, 
                    scopedDb, 
                    cancellationToken);
                
                results.Add(new TransactionBatchResultItemDto
                {
                    Index = i,
                    Decision = result
                });
            }
            catch (Exception ex) when (ex is ValidationException || 
                                      ex is ForbiddenException || 
                                      ex is NotFoundException ||
                                      ex is BadRequestException)
            {
                results.Add(new TransactionBatchResultItemDto
                {
                    Index = i,
                    Error = MapExceptionToApiError(ex, i)
                });
            }
            catch (Exception ex)
            {
                results.Add(new TransactionBatchResultItemDto
                {
                    Index = i,
                    Error = new ApiErrorDto
                    {
                        Code = "INTERNAL_SERVER_ERROR",
                        Message = "Внутренняя ошибка сервера",
                        TraceId = Guid.NewGuid().ToString(),
                        Timestamp = DateTime.UtcNow,
                        Path = "/api/v1/transactions/batch",
                        Details = new { index = i }
                    }
                });
            }
        }
        
        return new TransactionBatchResultDto
        {
            Items = results
        };
    }
    
    private async Task<TransactionDecisionDto> ProcessSingleTransaction(
        TransactionCreateRequestDto item,
        int index,
        Guid currentUserId,
        string currentUserRole,
        AntifraudContext db,
        CancellationToken cancellationToken)
    {
        Guid userId;
        if (currentUserRole == "ADMIN")
        {
            if (item.UserId == Guid.Empty)
            {
                throw new ValidationException($"Элемент {index}: userId обязателен для ADMIN", new List<FieldError>
                {
                    new() { Field = "userId", Issue = "Поле обязательно для ADMIN" }
                });
            }
            userId = item.UserId;
        }
        else
        {
            userId = currentUserId;
        }
        
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
        
        if (user == null)
        {
            throw new NotFoundException(
                message: $"Элемент {index}: Пользователь не найден или деактивирован",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/transactions/batch?index={index}"
            );
        }
        
        var activeRules = await db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        var transaction = new csharp.Models.Transaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Amount = item.Amount,
            Currency = item.Currency,
            MerchantId = item.MerchantId,
            MerchantCategoryCode = item.MerchantCategoryCode,
            TransactionTimestamp = item.Timestamp,
            IpAddress = item.IpAddress,
            DeviceId = item.DeviceId,
            Channel = item.Channel,
            Country = item.Location?.Country,
            City = item.Location?.City,
            Latitude = item.Location?.Latitude,
            Longitude = item.Location?.Longitude,
            Metadata = item.Metadata,
            CreatedAt = DateTime.UtcNow,
            IsFraud = false,
            Status = "PENDING"
        };
        
        var ruleResults = new List<csharp.Models.TransactionRuleResult>();
        var dtoRuleResults = new List<FraudRuleEvaluationResultDto>();
        bool isFraud = false;
        
        foreach (var rule in activeRules)
        {
            var result = _ruleEvaluator.EvaluateRule(rule, transaction, user);
            
            var ruleResult = new csharp.Models.TransactionRuleResult
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                RuleId = rule.Id,
                Matched = result.Matched,
                Description = result.Description,
                CreatedAt = DateTime.UtcNow
            };
            
            ruleResults.Add(ruleResult);
            dtoRuleResults.Add(result);
            
            if (result.Matched)
                isFraud = true;
        }
        
        transaction.Status = isFraud ? "DECLINED" : "APPROVED";
        transaction.IsFraud = isFraud;
        
        await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            await db.Transactions.AddAsync(transaction, cancellationToken);
            await db.TransactionRuleResults.AddRangeAsync(ruleResults, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
        }
        catch (Exception)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw;
        }
        
        return new TransactionDecisionDto
        {
            Transaction = MapToDto(transaction),
            RuleResults = dtoRuleResults
        };
    }
    
    private TransactionDto MapToDto(csharp.Models.Transaction transaction)
    {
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
            Metadata = transaction.Metadata,
            CreatedAt = transaction.CreatedAt ?? DateTime.UtcNow
        };
    }
    
    private ApiErrorDto MapExceptionToApiError(Exception ex, int index)
    {
        return ex switch
        {
            ValidationException validationEx => new ApiErrorDto
            {
                Code = "VALIDATION_FAILED",
                Message = validationEx.Message,
                TraceId = Guid.NewGuid().ToString(),
                Timestamp = DateTime.UtcNow,
                Path = $"/api/v1/transactions/batch?index={index}",
                Details = new { fieldErrors = validationEx.Errors }
            },
            ForbiddenException forbiddenEx => new ApiErrorDto
            {
                Code = forbiddenEx.Code,
                Message = forbiddenEx.Message,
                TraceId = forbiddenEx.TraceId,
                Timestamp = forbiddenEx.Timestamp,
                Path = forbiddenEx.Path
            },
            NotFoundException notFoundEx => new ApiErrorDto
            {
                Code = notFoundEx.Code,
                Message = notFoundEx.Message,
                TraceId = notFoundEx.TraceId,
                Timestamp = notFoundEx.Timestamp,
                Path = notFoundEx.Path
            },
            BadRequestException badRequestEx => new ApiErrorDto
            {
                Code = badRequestEx.Code,
                Message = badRequestEx.Message,
                TraceId = badRequestEx.TraceId,
                Timestamp = badRequestEx.Timestamp,
                Path = badRequestEx.Path
            },
            _ => new ApiErrorDto
            {
                Code = "INTERNAL_SERVER_ERROR",
                Message = "Внутренняя ошибка сервера",
                TraceId = Guid.NewGuid().ToString(),
                Timestamp = DateTime.UtcNow,
                Path = $"/api/v1/transactions/batch?index={index}"
            }
        };
    }
}