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

    public ValidateDslHandler(IHttpContextAccessor accessor, IServiceProvider serviceProvider,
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
            var firstNonWhitespace = GetFirstNonWhitespaceIndex(dslExpression);
            return new DslErrorDto
            {
                Code = "DSL_PARSE_ERROR",
                Message = "Выражение DSL должно быть от 3 до 2000 символов",
                Position = firstNonWhitespace,
                Near = GetNearContext(dslExpression, firstNonWhitespace, 20)
            };
        }

        return null;
    }

    private int GetFirstNonWhitespaceIndex(string expression)
    {
        for (int i = 0; i < expression.Length; i++)
        {
            if (!char.IsWhiteSpace(expression[i]))
                return i;
        }

        return 0;
    }

    private string GetNearContext(string expression, int position, int contextLength = 20)
    {
        if (string.IsNullOrEmpty(expression) || position < 0 || position >= expression.Length)
            return "";

        var start = Math.Max(0, position - contextLength / 2);
        var length = Math.Min(contextLength, expression.Length - start);

        if (start > 0)
            return "..." + expression.Substring(start, length);

        return expression.Substring(start, Math.Min(length, expression.Length));
    }

    private DslValidateResponseDto GetValidationResult(string dslExpression)
    {
        try
        {
            _logger.LogInformation("Starting DSL validation for expression: {Expression}", dslExpression);

            var parser = new DslParser(dslExpression);
            var parseResult = parser.Parse();

            _logger.LogInformation("Parse result: IsValid={IsValid}, ErrorCount={ErrorCount}",
                parseResult.IsValid, parseResult.Errors?.Count ?? 0);

            var errors = new List<DslErrorDto>();

            if (parseResult.Errors != null && parseResult.Errors.Count > 0)
            {
                foreach (var error in parseResult.Errors)
                {
                    _logger.LogDebug("DSL Error: Code={Code}, Message={Message}, Position={Position}",
                        error.Code, error.Message, error.Position);

                    var dslError = new DslErrorDto
                    {
                        Code = error.Code,
                        Message = error.Message,
                        Position = error.Position ?? 0,
                        Near = GetNearContext(dslExpression, error.Position ?? 0, 20)
                    };

                    errors.Add(dslError);
                }
            }

            return new DslValidateResponseDto
            {
                IsValid = parseResult.IsValid,
                NormalizedExpression = parseResult.IsValid ? parseResult.NormalizedExpression : null,
                Errors = errors
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating DSL expression");
            var firstNonWhitespace = GetFirstNonWhitespaceIndex(dslExpression);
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
                        Position = firstNonWhitespace,
                        Near = GetNearContext(dslExpression, firstNonWhitespace, 20)
                    }
                }
            };
        }
    }
}