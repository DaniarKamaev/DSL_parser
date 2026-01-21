using System.Text.RegularExpressions;
using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.FraudRuleDto;
using csharp.Features.DTO.TransactionDto;
using csharp.Features.FraudRules.CreateFraudRule;
using csharp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Transactions.CreateTransaction;

public class CreateTransactionHandler : IRequestHandler<CreateTransactionRequest, TransactionDecisionDto>
{
    private readonly AntifraudContext _db;
    private readonly RuleEvaluator _ruleEvaluator;
    private readonly IHttpContextAccessor _accessor;
    
    public CreateTransactionHandler(
        AntifraudContext db, 
        RuleEvaluator ruleEvaluator,
        IHttpContextAccessor accessor)
    {
        _db = db;
        _ruleEvaluator = ruleEvaluator;
        _accessor = accessor;
    }
    
    public async Task<TransactionDecisionDto> Handle(CreateTransactionRequest request, CancellationToken cancellationToken)
    {
        // Валидация входных данных
        var validationErrors = ValidateTransactionRequest(request);
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации полей транзакции", validationErrors);
        }
        
        var currentUserId = AuthHelper.GetCurrentUserId(_accessor);
        var currentUserRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        // Определяем userId для транзакции
        Guid userId;
        if (currentUserRole == "ADMIN")
        {
            if (request.UserId == Guid.Empty)
            {
                throw new ValidationException("userId обязателен для ADMIN", new List<FieldError>
                {
                    new() { Field = "userId", Issue = "Поле обязательно для ADMIN" }
                });
            }
            userId = request.UserId;
        }
        else
        {
            // USER: игнорируем userId из запроса, берем из токена
            userId = currentUserId;
        }
        
        // Проверяем существование и активность пользователя
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        
        if (user == null)
        {
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions"
            );
        }
        
        if (!user.IsActive)
        {
            throw new ForbiddenException(
                message: "Пользователь деактивирован",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/transactions"
            );
        }
    
        // Получаем активные правила
        var activeRules = await _db.FraudRules
            .Where(r => r.Enabled)
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        // Создаем транзакцию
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
            Channel = request.Channel,
            Country = request.Location?.Country,
            City = request.Location?.City,
            Latitude = request.Location?.Latitude,
            Longitude = request.Location?.Longitude,
            Metadata = request.Metadata,
            CreatedAt = DateTime.UtcNow,
            IsFraud = false,
            Status = "PENDING"
        };
        
        // Применяем правила
        var ruleResults = new List<TransactionRuleResult>();
        var dtoRuleResults = new List<FraudRuleEvaluationResultDto>();
        bool isFraud = false;
        
        foreach (var rule in activeRules)
        {
            var result = _ruleEvaluator.EvaluateRule(rule, transaction, user);
            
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
                isFraud = true;
        }
        
        // Устанавливаем финальный статус
        transaction.Status = isFraud ? "DECLINED" : "APPROVED";
        transaction.IsFraud = isFraud;
        
        // Сохраняем в БД
        await using var dbTransaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            await _db.Transactions.AddAsync(transaction, cancellationToken);
            await _db.TransactionRuleResults.AddRangeAsync(ruleResults, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            // app.ServiceProvider.GetRequiredService<ILogger<Program>>()
            //     .LogError(ex, "Error saving transaction");
            throw;
        }
        
        return new TransactionDecisionDto
        {
            Transaction = MapToDto(transaction),
            RuleResults = dtoRuleResults
        };
    }
    
    private List<FieldError> ValidateTransactionRequest(CreateTransactionRequest request)
    {
        var errors = new List<FieldError>();
        
        // Amount validation
        if (request.Amount < 0.01m || request.Amount > 999999999.99m)
        {
            errors.Add(new FieldError
            {
                Field = "amount",
                Issue = "Сумма должна быть от 0.01 до 999999999.99",
                RejectedValue = request.Amount
            });
        }
        
        // Currency validation (ISO 4217)
        if (string.IsNullOrWhiteSpace(request.Currency) || 
            !Regex.IsMatch(request.Currency, "^[A-Z]{3}$"))
        {
            errors.Add(new FieldError
            {
                Field = "currency",
                Issue = "Код валюты должен состоять из 3 заглавных букв (ISO 4217)",
                RejectedValue = request.Currency
            });
        }
        
        // Timestamp validation (не более 5 минут в будущее)
        if (request.Timestamp > DateTime.UtcNow.AddMinutes(5))
        {
            errors.Add(new FieldError
            {
                Field = "timestamp",
                Issue = "Время операции не может быть более чем на 5 минут в будущем",
                RejectedValue = request.Timestamp
            });
        }
        
        // MerchantId validation
        if (request.MerchantId?.Length > 64)
        {
            errors.Add(new FieldError
            {
                Field = "merchantId",
                Issue = "Идентификатор магазина не должен превышать 64 символа",
                RejectedValue = request.MerchantId
            });
        }
        
        // MerchantCategoryCode validation
        if (!string.IsNullOrEmpty(request.MerchantCategoryCode) && 
            !Regex.IsMatch(request.MerchantCategoryCode, @"^\d{4}$"))
        {
            errors.Add(new FieldError
            {
                Field = "merchantCategoryCode",
                Issue = "MCC-код должен состоять из 4 цифр",
                RejectedValue = request.MerchantCategoryCode
            });
        }
        
        // IpAddress validation
        if (request.IpAddress?.Length > 64)
        {
            errors.Add(new FieldError
            {
                Field = "ipAddress",
                Issue = "IP-адрес не должен превышать 64 символа",
                RejectedValue = request.IpAddress
            });
        }
        
        // DeviceId validation
        if (request.DeviceId?.Length > 128)
        {
            errors.Add(new FieldError
            {
                Field = "deviceId",
                Issue = "Идентификатор устройства не должен превышать 128 символов",
                RejectedValue = request.DeviceId
            });
        }
        
        // Channel validation
        if (!string.IsNullOrEmpty(request.Channel) &&
            !new[] { "WEB", "MOBILE", "POS", "OTHER" }.Contains(request.Channel.ToUpper()))
        {
            errors.Add(new FieldError
            {
                Field = "channel",
                Issue = "Канал должен быть одним из: WEB, MOBILE, POS, OTHER",
                RejectedValue = request.Channel
            });
        }
        
        // Location validation
        if (request.Location != null)
        {
            if (!string.IsNullOrEmpty(request.Location.Country) && 
                !Regex.IsMatch(request.Location.Country, @"^[A-Z]{2}$"))
            {
                errors.Add(new FieldError
                {
                    Field = "location.country",
                    Issue = "Код страны должен состоять из 2 заглавных букв (ISO 3166-1 alpha-2)",
                    RejectedValue = request.Location.Country
                });
            }
            
            if (request.Location.City?.Length > 128)
            {
                errors.Add(new FieldError
                {
                    Field = "location.city",
                    Issue = "Название города не должно превышать 128 символов",
                    RejectedValue = request.Location.City
                });
            }
            
            // Проверка координат: либо оба, либо ни одного
            if ((request.Location.Latitude.HasValue && !request.Location.Longitude.HasValue) ||
                (!request.Location.Latitude.HasValue && request.Location.Longitude.HasValue))
            {
                errors.Add(new FieldError
                {
                    Field = "location",
                    Issue = "Широта и долгота должны быть указаны вместе",
                    RejectedValue = request.Location
                });
            }
            
            if (request.Location.Latitude.HasValue && 
                (request.Location.Latitude < -90 || request.Location.Latitude > 90))
            {
                errors.Add(new FieldError
                {
                    Field = "location.latitude",
                    Issue = "Широта должна быть в диапазоне от -90 до 90",
                    RejectedValue = request.Location.Latitude
                });
            }
            
            if (request.Location.Longitude.HasValue && 
                (request.Location.Longitude < -180 || request.Location.Longitude > 180))
            {
                errors.Add(new FieldError
                {
                    Field = "location.longitude",
                    Issue = "Долгота должна быть в диапазоне от -180 до 180",
                    RejectedValue = request.Location.Longitude
                });
            }
        }
        
        return errors;
    }
    
    private TransactionDto MapToDto(Transaction transaction)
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
}