using System.Text.Json;
using csharp.Models;
using System.Text.RegularExpressions;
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
using Microsoft.Extensions.Logging;

namespace csharp.Features.Transactions.CreateTransaction;

public class CreateTransactionHandler : IRequestHandler<CreateTransactionRequest, TransactionDecisionDto>
{
    private readonly AntifraudContext _db;
    private readonly RuleEvaluator _ruleEvaluator;
    private readonly IHttpContextAccessor _accessor;
    private readonly ILogger<CreateTransactionHandler> _logger;
    
    public CreateTransactionHandler(
        AntifraudContext db, 
        RuleEvaluator ruleEvaluator,
        IHttpContextAccessor accessor,
        ILogger<CreateTransactionHandler> logger)
    {
        _db = db;
        _ruleEvaluator = ruleEvaluator;
        _accessor = accessor;
        _logger = logger;
    }
    
    public async Task<TransactionDecisionDto> Handle(CreateTransactionRequest request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Начало обработки создания транзакции. Amount: {Amount}, Currency: {Currency}", 
            request.Amount, request.Currency);
        
        var validationErrors = ValidateTransactionRequest(request);
        if (validationErrors.Any())
        {
            _logger.LogWarning("Ошибки валидации транзакции: {ErrorCount} ошибок", validationErrors.Count);
            throw new ValidationException("Ошибка валидации полей транзакции", validationErrors);
        }
        
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        _logger.LogDebug("Текущий пользователь: ID={UserId}, Role={UserRole}", currentUserId, currentUserRole);
        
        Guid userId;
        if (currentUserRole == "ADMIN")
        {
            if (request.UserId == Guid.Empty)
            {
                _logger.LogWarning("ADMIN не указал userId при создании транзакции");
                throw new ValidationException("userId обязателен для ADMIN", new List<FieldError>
                {
                    new() { Field = "userId", Issue = "Поле обязательно для ADMIN" }
                });
            }
            userId = request.UserId;
            _logger.LogDebug("ADMIN создает транзакцию для пользователя: {TargetUserId}", userId);
        }
        else
        {
            if (request.UserId != Guid.Empty && request.UserId != currentUserId)
            {
                _logger.LogWarning("USER пытается создать транзакцию для другого пользователя: {RequestedUserId}", request.UserId);
                throw new ForbiddenException(
                    message: "Недостаточно прав для создания транзакции для другого пользователя",
                    code: "FORBIDDEN",
                    traceId: Guid.NewGuid().ToString(),
                    path: "/api/v1/transactions"
                );
            }
            userId = currentUserId;
            _logger.LogDebug("USER создает транзакцию для себя: {UserId}", userId);
        }
        
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        
        if (user == null)
        {
            _logger.LogWarning("Пользователь не найден: {UserId}", userId);
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions",
                details: new { userId = userId }
            );
        }
        
        if (!user.IsActive)
        {
            _logger.LogWarning("Попытка создания транзакции для деактивированного пользователя: {UserId}", userId);
            throw new ForbiddenException(
                message: "Пользователь деактивирован",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions"
            );
        }
    
        var activeRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        _logger.LogInformation("Загружено активных правил: {RuleCount}", activeRules.Count);
        
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Amount = request.Amount,
            Currency = request.Currency,
            MerchantId = request.MerchantId,
            MerchantCategoryCode = request.MerchantCategoryCode,
            TransactionTimestamp = request.Timestamp,
            IpAddress = request.IpAddress,
            DeviceId = request.DeviceId,
            Channel = request.Channel?.ToUpper(),
            Country = request.Location?.Country,
            City = request.Location?.City,
            Latitude = request.Location?.Latitude,
            Longitude = request.Location?.Longitude,
            Metadata = request.Metadata != null 
                ? JsonSerializer.Serialize(request.Metadata)
                : null,
            CreatedAt = DateTime.UtcNow,
            IsFraud = false,
            Status = "PENDING"
        };
        
        _logger.LogDebug("Создана транзакция: ID={TransactionId}, UserId={UserId}", transaction.Id, transaction.UserId);
        
        var ruleResults = new List<TransactionRuleResult>();
        var dtoRuleResults = new List<FraudRuleEvaluationResultDto>();
        bool isFraud = false;
        
        _logger.LogDebug("Начинаем оценку правил для транзакции {TransactionId}", transaction.Id);
        
        foreach (var rule in activeRules)
        {
            try
            {
                _logger.LogDebug("Оценка правила: {RuleName} (ID: {RuleId}, Priority: {Priority})", 
                    rule.Name, rule.Id, rule.Priority);
                
                var result = _ruleEvaluator.EvaluateRule(rule, transaction, user);
                
                _logger.LogDebug("Результат оценки правила {RuleId}: Matched={Matched}", 
                    rule.Id, result.Matched);
                
                if (string.IsNullOrWhiteSpace(result.Description))
                {
                    result.Description = $"Правило '{rule.Name}' " + (result.Matched ? "сработало" : "не сработало");
                }
                
                var ruleResult = new TransactionRuleResult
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
                {
                    isFraud = true;
                    _logger.LogDebug("Правило {RuleId} сработало, транзакция помечена как фрод", rule.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при оценке правила {RuleId}: {ErrorMessage}", rule.Id, ex.Message);
                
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
                
                var ruleResult = new TransactionRuleResult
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
        
        _logger.LogInformation("Транзакция {TransactionId} оценена. Статус: {Status}, IsFraud: {IsFraud}, Сработало правил: {MatchedCount}/{TotalRules}", 
            transaction.Id, transaction.Status, transaction.IsFraud, 
            dtoRuleResults.Count(r => r.Matched), dtoRuleResults.Count);
        
        await using var dbTransaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            _logger.LogDebug("Сохранение транзакции и результатов в БД");
            await _db.Transactions.AddAsync(transaction, cancellationToken);
            await _db.TransactionRuleResults.AddRangeAsync(ruleResults, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
            
            _logger.LogInformation("Транзакция {TransactionId} успешно сохранена в БД", transaction.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка сохранения транзакции {TransactionId} в БД", transaction.Id);
            await dbTransaction.RollbackAsync(cancellationToken);
            throw new Exception($"Ошибка сохранения транзакции: {ex.Message}", ex);
        }
        
        dtoRuleResults = dtoRuleResults
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.RuleId)
            .ToList();
        
        var response = new TransactionDecisionDto
        {
            Transaction = MapToDto(transaction),
            RuleResults = dtoRuleResults
        };
        
        _logger.LogInformation("Транзакция {TransactionId} успешно создана", transaction.Id);
        
        return response;
    }
    
    private List<FieldError> ValidateTransactionRequest(CreateTransactionRequest request)
    {
        var errors = new List<FieldError>();
        
        if (request.Amount <= 0)
        {
            errors.Add(new FieldError
            {
                Field = "amount",
                Issue = "must be > 0",
                RejectedValue = request.Amount
            });
        }
        else if (request.Amount < 0.01m)
        {
            errors.Add(new FieldError
            {
                Field = "amount",
                Issue = "must be >= 0.01",
                RejectedValue = request.Amount
            });
        }
        else if (request.Amount > 999999999.99m)
        {
            errors.Add(new FieldError
            {
                Field = "amount",
                Issue = "must be <= 999999999.99",
                RejectedValue = request.Amount
            });
        }
        
        if (string.IsNullOrWhiteSpace(request.Currency))
        {
            errors.Add(new FieldError
            {
                Field = "currency",
                Issue = "is required",
                RejectedValue = request.Currency
            });
        }
        else if (!Regex.IsMatch(request.Currency, "^[A-Z]{3}$"))
        {
            errors.Add(new FieldError
            {
                Field = "currency",
                Issue = "must be a valid ISO 4217 currency code (3 uppercase letters)",
                RejectedValue = request.Currency
            });
        }
        
        if (request.Timestamp == default(DateTime))
        {
            errors.Add(new FieldError
            {
                Field = "timestamp",
                Issue = "is required",
                RejectedValue = request.Timestamp
            });
        }
        
        if (request.Timestamp > DateTime.UtcNow.AddMinutes(5))
        {
            errors.Add(new FieldError
            {
                Field = "timestamp",
                Issue = "must not be more than 5 minutes in the future",
                RejectedValue = request.Timestamp
            });
        }
        
        if (request.MerchantId?.Length > 64)
        {
            errors.Add(new FieldError
            {
                Field = "merchantId",
                Issue = "must not exceed 64 characters",
                RejectedValue = request.MerchantId
            });
        }
        
        if (!string.IsNullOrEmpty(request.MerchantCategoryCode) && 
            !Regex.IsMatch(request.MerchantCategoryCode, @"^\d{4}$"))
        {
            errors.Add(new FieldError
            {
                Field = "merchantCategoryCode",
                Issue = "must be 4 digits",
                RejectedValue = request.MerchantCategoryCode
            });
        }
        
        if (request.IpAddress?.Length > 64)
        {
            errors.Add(new FieldError
            {
                Field = "ipAddress",
                Issue = "must not exceed 64 characters",
                RejectedValue = request.IpAddress
            });
        }
        
        if (request.DeviceId?.Length > 128)
        {
            errors.Add(new FieldError
            {
                Field = "deviceId",
                Issue = "must not exceed 128 characters",
                RejectedValue = request.DeviceId
            });
        }
        
        if (!string.IsNullOrEmpty(request.Channel))
        {
            var upperChannel = request.Channel.ToUpper();
            if (!new[] { "WEB", "MOBILE", "POS", "OTHER" }.Contains(upperChannel))
            {
                errors.Add(new FieldError
                {
                    Field = "channel",
                    Issue = "must be one of: WEB, MOBILE, POS, OTHER",
                    RejectedValue = request.Channel
                });
            }
        }
        
        if (request.Location != null)
        {
            if (!string.IsNullOrEmpty(request.Location.Country) && 
                !Regex.IsMatch(request.Location.Country, @"^[A-Z]{2}$"))
            {
                errors.Add(new FieldError
                {
                    Field = "location.country",
                    Issue = "must be a valid ISO 3166-1 alpha-2 country code (2 uppercase letters)",
                    RejectedValue = request.Location.Country
                });
            }
            
            if (request.Location.City?.Length > 128)
            {
                errors.Add(new FieldError
                {
                    Field = "location.city",
                    Issue = "must not exceed 128 characters",
                    RejectedValue = request.Location.City
                });
            }
            
            if ((request.Location.Latitude.HasValue && !request.Location.Longitude.HasValue) ||
                (!request.Location.Latitude.HasValue && request.Location.Longitude.HasValue))
            {
                errors.Add(new FieldError
                {
                    Field = "location",
                    Issue = "latitude and longitude must be specified together",
                    RejectedValue = request.Location
                });
            }
            
            if (request.Location.Latitude.HasValue && 
                (request.Location.Latitude < -90 || request.Location.Latitude > 90))
            {
                errors.Add(new FieldError
                {
                    Field = "location.latitude",
                    Issue = "must be between -90 and 90",
                    RejectedValue = request.Location.Latitude
                });
            }
            
            if (request.Location.Longitude.HasValue && 
                (request.Location.Longitude < -180 || request.Location.Longitude > 180))
            {
                errors.Add(new FieldError
                {
                    Field = "location.longitude",
                    Issue = "must be between -180 and 180",
                    RejectedValue = request.Location.Longitude
                });
            }
        }
        
        return errors;
    }
    
    private TransactionDto MapToDto(Transaction transaction)
    {
        object metadata = new object();
        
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