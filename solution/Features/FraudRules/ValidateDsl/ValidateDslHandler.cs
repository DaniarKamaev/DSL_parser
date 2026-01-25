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
    private readonly ILogger _logger;
    
    public ValidateDslHandler(IHttpContextAccessor accessor, IServiceProvider serviceProvider, ILogger<ValidateDslHandler> logger)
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
        
        return null;
    }
    
    private DslValidateResponseDto GetValidationResult(string dslExpression)
    {
        try
        {
            var parser = new DslParser(dslExpression);
            var parseResult = parser.Parse();
            
            var errors = parseResult.Errors?.Select(e => new DslErrorDto
            {
                Code = e.Code,
                Message = e.Message,
                Position = e.Position,
                Near = e.Near,
            }).ToList() ?? new List<DslErrorDto>();
            foreach (var error in errors)
            {
                _logger.LogInformation("Near cообщение" + error.Near);
                _logger.LogInformation("!!!!!");
            }
            
            var response = new DslValidateResponseDto
            {
                IsValid = parseResult.IsValid,
                NormalizedExpression = parseResult.IsValid ? parseResult.NormalizedExpression : null,
                Errors = errors
            };
            
            return response;
        }
        catch (Exception ex)
        {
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