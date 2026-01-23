using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.DTO.DslDto;
using csharp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.CreateFraudRule;

public class CreateFraudRuleHandler : IRequestHandler<CreateFraudRuleRequest, FraudRuleDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly IServiceProvider _serviceProvider;
    
    public CreateFraudRuleHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor,
        IServiceProvider serviceProvider)
    {
        _db = db;
        _accessor = accessor;
        _serviceProvider = serviceProvider;
    }
    
    public async Task<FraudRuleDto> Handle(CreateFraudRuleRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для создания правил фрода",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules"
            );
        }
        
        var validationErrors = ValidateFraudRuleRequest(request);
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации полей правила", validationErrors);
        }
        
        var existingRule = await _db.FraudRules
            .FirstOrDefaultAsync(r => r.Name == request.Name, cancellationToken);
        
        if (existingRule != null)
        {
            throw new ConflictException(
                message: "Правило с таким именем уже существует",
                code: "RULE_NAME_ALREADY_EXISTS",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules"
                //details: new { name = request.Name }
            );
        }
        
        var dslValidationResult = ValidateDslExpression(request.DslExpression);
        if (!dslValidationResult.IsValid)
        {
            throw new ValidationException("Невалидное выражение DSL", 
                dslValidationResult.Errors.Select(e => new FieldError
                {
                    Field = "dslExpression",
                    Issue = e.Message,
                    RejectedValue = request.DslExpression
                }).ToList());
        }
        
        var fraudRule = new FraudRule
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            DslExpression = request.DslExpression,
            Enabled = request.Enabled,
            Priority = request.Priority,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        await _db.FraudRules.AddAsync(fraudRule, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        
        return MapToDto(fraudRule);
    }
    
    private List<FieldError> ValidateFraudRuleRequest(CreateFraudRuleRequest request)
    {
        var errors = new List<FieldError>();
        
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors.Add(new FieldError
            {
                Field = "name",
                Issue = "Название правила обязательно"
            });
        }
        else if (request.Name.Length < 3 || request.Name.Length > 120)
        {
            errors.Add(new FieldError
            {
                Field = "name",
                Issue = "Название правила должно быть от 3 до 120 символов",
                RejectedValue = request.Name
            });
        }
        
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
        
        if (request.Description?.Length > 500)
        {
            errors.Add(new FieldError
            {
                Field = "description",
                Issue = "Описание не должно превышать 500 символов",
                RejectedValue = request.Description
            });
        }
        
        if (request.Priority < 1)
        {
            errors.Add(new FieldError
            {
                Field = "priority",
                Issue = "Приоритет должен быть >= 1",
                RejectedValue = request.Priority
            });
        }
        
        return errors;
    }
    
    private (bool IsValid, List<DslError> Errors) ValidateDslExpression(string dslExpression)
    {
        try
        {
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(dslExpression);
            var parseResult = parser.Parse();
            
            return (parseResult.IsValid, parseResult.Errors);
        }
        catch (Exception ex)
        {
            return (false, new List<DslError>
            {
                new DslError
                {
                    Code = "DSL_PARSE_ERROR",
                    Message = $"Ошибка при парсинге выражения: {ex.Message}"
                }
            });
        }
    }
    
    private FraudRuleDto MapToDto(FraudRule fraudRule)
    {
        return new FraudRuleDto
        {
            Id = fraudRule.Id,
            Name = fraudRule.Name,
            Description = fraudRule.Description,
            DslExpression = fraudRule.DslExpression,
            Enabled = fraudRule.Enabled,
            Priority = fraudRule.Priority,
            CreatedAt = fraudRule.CreatedAt,
            UpdatedAt = fraudRule.UpdatedAt
        };
    }
}