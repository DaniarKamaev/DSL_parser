using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;
using MediatR;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.FraudRules.CreateFraudRule;

namespace csharp.Features.FraudRules.ValidateDsl;

public class ValidateDslHandler : IRequestHandler<ValidateDslRequest, DslValidateResponseDto>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly IServiceProvider _serviceProvider;
    
    public ValidateDslHandler(IHttpContextAccessor accessor, IServiceProvider serviceProvider)
    {
        _accessor = accessor;
        _serviceProvider = serviceProvider;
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
        
        var validationErrors = ValidateDslRequest(request);
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации полей", validationErrors);
        }
        
        var result = GetValidationResult(request.DslExpression);
        
        return Task.FromResult(result);
    }
    
    private List<FieldError> ValidateDslRequest(ValidateDslRequest request)
    {
        var errors = new List<FieldError>();
        
        if (string.IsNullOrWhiteSpace(request.DslExpression))
        {
            errors.Add(new FieldError
            {
                Field = "dslExpression",
                Issue = "Выражение DSL обязательно"
            });
        }
        else if (request.DslExpression.Length < 3 || request.DslExpression.Length > 2000)
        {
            errors.Add(new FieldError
            {
                Field = "dslExpression",
                Issue = "Выражение DSL должно быть от 3 до 2000 символов",
                RejectedValue = request.DslExpression
            });
        }
        
        return errors;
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
                Errors = parseResult.Errors.Select(e => new DslErrorDto
                {
                    Code = e.Code,
                    Message = e.Message,
                    Position = e.Position,
                    Near = e.Near
                }).ToList()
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
                        Message = $"Ошибка при парсинге выражения: {ex.Message}"
                    }
                }
            };
        }
    }
}