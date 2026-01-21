using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;
using MediatR;
using System.Text.RegularExpressions;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.FraudRules.CreateFraudRule;

namespace csharp.Features.FraudRules.ValidateDsl;

public class ValidateDslHandler : IRequestHandler<ValidateDslRequest, DslValidateResponseDto>
{
    private readonly IHttpContextAccessor _accessor;
    private readonly DslParser _dslParser;
    
    public ValidateDslHandler(IHttpContextAccessor accessor, DslParser dslParser)
    {
        _accessor = accessor;
        _dslParser = dslParser;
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
        
        var result = GetTier0ValidationResult(request.DslExpression);
        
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
    
    private DslValidateResponseDto GetTier0ValidationResult(string dslExpression)
    {
        return new DslValidateResponseDto
        {
            IsValid = false,
            NormalizedExpression = null,
            Errors = new List<DslErrorDto>
            {
                new()
                {
                    Code = "DSL_NOT_IMPLEMENTED",
                    Message = "DSL парсер находится на уровне 0 (не реализован). Всегда возвращает false."
                }
            }
        };
    }
    
    private DslValidateResponseDto GetRealValidationResult(string dslExpression)
    {
        try
        {
            var parseResult = _dslParser.Parse();
            
            return new DslValidateResponseDto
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