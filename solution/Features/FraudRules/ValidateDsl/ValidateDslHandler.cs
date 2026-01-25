using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;
using MediatR;

namespace csharp.Features.FraudRules.ValidateDsl;

public class ValidateDslHandler : IRequestHandler<ValidateDslRequest, DslValidateResponseDto>
{
    private readonly Func<string, DslParser> _createParser;
    
    public ValidateDslHandler(Func<string, DslParser> createParser)
    {
        _createParser = createParser;
    }
    
    public Task<DslValidateResponseDto> Handle(ValidateDslRequest request, CancellationToken cancellationToken)
    {
        var dslExpression = request.DslExpression?.Trim() ?? "";
        
        // Базовая проверка длины
        if (dslExpression.Length < 3 || dslExpression.Length > 2000)
        {
            return Task.FromResult(new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto>
                {
                    new()
                    {
                        Code = "DSL_PARSE_ERROR",
                        Message = "Выражение DSL должно быть от 3 до 2000 символов",
                        Position = 0,
                        Near = dslExpression.Length > 20 ? dslExpression[..20] + "..." : dslExpression
                    }
                }
            });
        }
        
        try
        {
            var parser = _createParser(dslExpression);
            var parseResult = parser.Parse();
            
            var response = new DslValidateResponseDto
            {
                IsValid = parseResult.IsValid,
                NormalizedExpression = parseResult.IsValid ? parseResult.NormalizedExpression : null,
                Errors = parseResult.Errors?.Select(e => new DslErrorDto
                {
                    Code = e.Code ?? "DSL_PARSE_ERROR",
                    Message = e.Message,
                    Position = e.Position,
                    Near = e.Near
                }).ToList() ?? new List<DslErrorDto>()
            };
            
            if (parseResult.IsValid && parseResult.Expression == null)
            {
                response.IsValid = false;
                response.Errors.Add(new DslErrorDto
                {
                    Code = "DSL_PARSE_ERROR",
                    Message = "Пустое выражение",
                    Position = 0,
                    Near = ""
                });
            }
            
            return Task.FromResult(response);
        }
        catch (ParseException ex)
        {
            return Task.FromResult(new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto>
                {
                    new()
                    {
                        Code = "DSL_PARSE_ERROR",
                        Message = ex.Message,
                        Position = ex.Position,
                        Near = ex.Near
                    }
                }
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new DslValidateResponseDto
            {
                IsValid = false,
                NormalizedExpression = null,
                Errors = new List<DslErrorDto>
                {
                    new()
                    {
                        Code = "DSL_PARSE_ERROR",
                        Message = $"Ошибка при парсинге: {ex.Message}",
                        Position = 0,
                        Near = dslExpression.Length > 20 ? dslExpression[..20] + "..." : dslExpression
                    }
                }
            });
        }
    }
}