using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;
using MediatR;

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
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для валидации DSL",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules/validate"
            );
        }
        
        var basicValidationError = ValidateBasicConstraints(request.DslExpression);
        if (basicValidationError != null)
        {
            return Task.FromResult(new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto> { basicValidationError }
            });
        }
        
        var result = GetValidationResult(request.DslExpression);
        
        return Task.FromResult(result);
    }
    
    private DslErrorDto? ValidateBasicConstraints(string dslExpression)
    {
        if (string.IsNullOrWhiteSpace(dslExpression))
        {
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
            return new DslErrorDto
            {
                Code = "DSL_PARSE_ERROR",
                Message = "Выражение DSL должно быть от 3 до 2000 символов",
                Position = 0,
                Near = dslExpression.Length > 20 ? dslExpression.Substring(0, 20) + "..." : dslExpression
            };
        }
        
        if (dslExpression.Trim().StartsWith(";") || dslExpression.Trim().EndsWith(";"))
        {
            return new DslErrorDto
            {
                Code = "DSL_PARSE_ERROR",
                Message = "Выражение не должно начинаться или заканчиваться точкой с запятой",
                Position = dslExpression.Trim().StartsWith(";") ? 0 : dslExpression.Length - 1,
                Near = dslExpression.Length > 20 ? dslExpression.Substring(0, 20) + "..." : dslExpression
            };
        }
        
        return null;
    }
    
    private DslValidateResponseDto GetValidationResult(string dslExpression)
    {
        try
        {
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(dslExpression);
            var parseResult = parser.Parse();
            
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
            
            _logger.LogInformation("DSL валидация завершена. Валидно: {IsValid}", response.IsValid);
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге DSL выражения");
            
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