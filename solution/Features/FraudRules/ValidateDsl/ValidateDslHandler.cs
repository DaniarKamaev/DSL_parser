using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;
using MediatR;
using Microsoft.Extensions.Logging;

namespace csharp.Features.FraudRules.ValidateDsl;

public class ValidateDslHandler : IRequestHandler<ValidateDslRequest, DslValidateResponseDto>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ValidateDslHandler> _logger;
    
    public ValidateDslHandler(
        IHttpContextAccessor accessor, 
        IServiceProvider serviceProvider,
        ILogger<ValidateDslHandler> logger)
    {
        _accessor = accessor;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }
    
    public Task<DslValidateResponseDto> Handle(ValidateDslRequest request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Начало обработки валидации DSL: {Expression}", request.DslExpression);
        
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        _logger.LogDebug("Роль пользователя: {Role}", userRole);
        
        if (userRole != "ADMIN")
        {
            _logger.LogWarning("Попытка валидации DSL не-админом. Роль: {Role}", userRole);
            throw new ForbiddenException(
                message: "Недостаточно прав для валидации DSL",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules/validate"
            );
        }
        
        _logger.LogDebug("Проверка базовых ограничений");
        var basicValidationError = ValidateBasicConstraints(request.DslExpression);
        if (basicValidationError != null)
        {
            _logger.LogWarning("Не пройдены базовые ограничения: {Error}", basicValidationError.Message);
            return Task.FromResult(new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto> { basicValidationError }
            });
        }
        
        _logger.LogDebug("Начинаем парсинг выражения");
        var result = GetValidationResult(request.DslExpression);
        
        _logger.LogInformation("Валидация DSL завершена. Результат: {IsValid}, Ошибок: {ErrorCount}", 
            result.IsValid, result.Errors?.Count ?? 0);
        
        if (!result.IsValid && result.Errors?.Any() == true)
        {
            foreach (var error in result.Errors)
            {
                _logger.LogDebug("Ошибка валидации: {Code} - {Message} (позиция {Position}, near: {Near})",
                    error.Code, error.Message, error.Position, error.Near);
            }
        }
        
        return Task.FromResult(result);
    }
    
    private DslErrorDto? ValidateBasicConstraints(string dslExpression)
    {
        _logger.LogTrace("Проверка базовых ограничений для выражения длиной {Length}", dslExpression?.Length ?? 0);
        
        if (string.IsNullOrWhiteSpace(dslExpression))
        {
            _logger.LogDebug("Выражение пустое");
            return new DslErrorDto
            {
                Code = "DSL_PARSE_ERROR",
                Message = "Выражение DSL не может быть пустым",
                Position = 0,
                Near = ""
            };
        }
        
        if (dslExpression.Length < 3 || dslExpression.Length > 2000)
        {
            _logger.LogDebug("Некорректная длина выражения: {Length}", dslExpression.Length);
            return new DslErrorDto
            {
                Code = "DSL_PARSE_ERROR",
                Message = "Выражение DSL должно быть от 3 до 2000 символов",
                Position = 0,
                Near = dslExpression.Length > 20 ? dslExpression.Substring(0, 20) + "..." : dslExpression
            };
        }
        
        _logger.LogTrace("Базовые ограничения пройдены");
        return null;
    }
    
    private DslValidateResponseDto GetValidationResult(string dslExpression)
    {
        try
        {
            _logger.LogDebug("Создание парсера DSL");
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(dslExpression);
            
            _logger.LogDebug("Парсинг выражения");
            var parseResult = parser.Parse();
            
            _logger.LogDebug("Результат парсинга: IsValid={IsValid}, Errors={ErrorCount}, Normalized={Normalized}",
                parseResult.IsValid, parseResult.Errors?.Count ?? 0, parseResult.NormalizedExpression);
            
            var response = new DslValidateResponseDto
            {
                IsValid = parseResult.IsValid,
                NormalizedExpression = parseResult.IsValid ? parseResult.NormalizedExpression : null,
                Errors = parseResult.Errors?.Select(e => new DslErrorDto
                {
                    Code = e.Code,
                    Message = e.Message,
                    Position = e.Position,
                    Near = e.Near
                }).ToList() ?? new List<DslErrorDto>()
            };
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге DSL выражения: {Expression}", dslExpression);
            
            return new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto>
                {
                    new()
                    {
                        Code = "DSL_PARSE_ERROR",
                        Message = $"Ошибка при парсинге выражения: {ex.Message}",
                        Position = 0,
                        Near = dslExpression.Length > 20 ? dslExpression.Substring(0, 20) + "..." : dslExpression
                    }
                }
            };
        }
    }
}