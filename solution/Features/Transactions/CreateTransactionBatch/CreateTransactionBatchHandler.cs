using System.Text.Json;
using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.DTO.TransactionDto.Metadata;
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
        var httpContext = _accessor.HttpContext;
        var path = httpContext?.Request.Path ?? "/api/v1/transactions/batch";
        var traceId = httpContext?.TraceIdentifier ?? Guid.NewGuid().ToString();
        
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        var validationErrors = new List<FieldError>();
        
        if (request.Items == null || request.Items.Count == 0)
        {
            validationErrors.Add(new FieldError
            {
                Field = "items",
                Issue = "массив не может быть пустым",
                RejectedValue = request.Items
            });
        }
        
        if (request.Items != null && request.Items.Count > 500)
        {
            validationErrors.Add(new FieldError
            {
                Field = "items",
                Issue = "максимальный размер батча - 500 элементов",
                RejectedValue = request.Items.Count
            });
        }
        
        if (validationErrors.Any())
        {
            throw new ValidationException("Некоторые поля не прошли валидацию", validationErrors);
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
                    Error = MapExceptionToApiError(ex, i, path, traceId)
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
                        TraceId = traceId,
                        Timestamp = DateTime.UtcNow,
                        Path = path,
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
        var validationErrors = ValidateTransactionRequest(item, index);
        if (validationErrors.Any())
        {
            throw new ValidationException("Некоторые поля не прошли валидацию", validationErrors);
        }
        
        if (currentUserRole == "USER" && item.UserId != currentUserId)
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions/batch"
            );
        }
        Guid userId = currentUserRole == "ADMIN" ? item.UserId : currentUserId;
        
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        
        if (user == null)
        {
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions/batch",
                details: new { userId = userId }
            );
        }
        
        if (!user.IsActive)
        {
            throw new ForbiddenException(
                message: "Пользователь деактивирован",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions/batch"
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
            Channel = item.Channel?.ToUpper(),
            Country = item.Location?.Country,
            City = item.Location?.City,
            Latitude = item.Location?.Latitude,
            Longitude = item.Location?.Longitude,
            Metadata = item.Metadata != null 
                ? JsonSerializer.Serialize(item.Metadata)
                : null,
            CreatedAt = DateTime.UtcNow,
            IsFraud = false,
            Status = "PENDING"
        };
        
        var ruleResults = new List<csharp.Models.TransactionRuleResult>();
        var dtoRuleResults = new List<FraudRuleEvaluationResultDto>();
        bool isFraud = false;
        
        foreach (var rule in activeRules)
        {
            try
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
            catch (Exception ex)
            {
                var errorResult = new FraudRuleEvaluationResultDto
                {
                    RuleId = rule.Id,
                    RuleName = rule.Name,
                    Priority = rule.Priority,
                    Enabled = rule.Enabled,
                    Matched = false,
                    Description = $"Ошибка при вычислении правила: {ex.Message}"
                };
                
                dtoRuleResults.Add(errorResult);
                
                var ruleResult = new csharp.Models.TransactionRuleResult
                {
                    Id = Guid.NewGuid(),
                    TransactionId = transaction.Id,
                    RuleId = rule.Id,
                    Matched = false,
                    Description = errorResult.Description,
                    CreatedAt = DateTime.UtcNow
                };
                
                ruleResults.Add(ruleResult);
            }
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
    
    private List<FieldError> ValidateTransactionRequest(TransactionCreateRequestDto request, int index)
    {
        var errors = new List<FieldError>();
        
        if (request.Amount <= 0)
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].amount",
                Issue = "must be >= 0.01",
                RejectedValue = request.Amount
            });
        }
        else if (request.Amount > 999999999.99m)
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].amount",
                Issue = "must be <= 999999999.99",
                RejectedValue = request.Amount
            });
        }
        
        if (string.IsNullOrWhiteSpace(request.Currency))
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].currency",
                Issue = "is required",
                RejectedValue = request.Currency
            });
        }
        else if (!System.Text.RegularExpressions.Regex.IsMatch(request.Currency, "^[A-Z]{3}$"))
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].currency",
                Issue = "must be a valid ISO 4217 currency code (3 uppercase letters)",
                RejectedValue = request.Currency
            });
        }
        
        if (request.Timestamp > DateTime.UtcNow.AddMinutes(5))
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].timestamp",
                Issue = "must not be more than 5 minutes in the future",
                RejectedValue = request.Timestamp
            });
        }
        
        if ((request.Location?.Latitude.HasValue ?? false) != (request.Location?.Longitude.HasValue ?? false))
        {
            errors.Add(new FieldError
            {
                Field = $"items[{index}].location",
                Issue = "latitude and longitude must be both present or both absent",
                RejectedValue = request.Location
            });
        }
        
        return errors;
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
    
    private ApiErrorDto MapExceptionToApiError(Exception ex, int index, string path, string traceId)
    {
        return ex switch
        {
            ValidationException validationEx => new ApiErrorDto
            {
                Code = "VALIDATION_FAILED",
                Message = validationEx.Message,
                TraceId = traceId,
                Timestamp = DateTime.UtcNow,
                Path = path,
                Details = new { index = index, fieldErrors = validationEx.Errors }
            },
            ForbiddenException forbiddenEx => new ApiErrorDto
            {
                Code = forbiddenEx.Code,
                Message = forbiddenEx.Message,
                TraceId = forbiddenEx.TraceId,
                Timestamp = forbiddenEx.Timestamp,
                Path = forbiddenEx.Path,
                Details = new { index = index }
            },
            NotFoundException notFoundEx => new ApiErrorDto
            {
                Code = notFoundEx.Code,
                Message = notFoundEx.Message,
                TraceId = notFoundEx.TraceId,
                Timestamp = notFoundEx.Timestamp,
                Path = notFoundEx.Path,
                Details = notFoundEx.Details
            },
            BadRequestException badRequestEx => new ApiErrorDto
            {
                Code = badRequestEx.Code,
                Message = badRequestEx.Message,
                TraceId = badRequestEx.TraceId,
                Timestamp = badRequestEx.Timestamp,
                Path = badRequestEx.Path,
                Details = new { index = index }
            },
            _ => new ApiErrorDto
            {
                Code = "INTERNAL_SERVER_ERROR",
                Message = "Внутренняя ошибка сервера",
                TraceId = traceId,
                Timestamp = DateTime.UtcNow,
                Path = path,
                Details = new { index = index }
            }
        };
    }
}