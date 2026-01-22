using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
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
                message: "Недостаточно прав для создания правила",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules"
            );
        }
        
        var validationErrors = new List<FieldError>();
        
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length < 3 || request.Name.Length > 120)
        {
            validationErrors.Add(new FieldError
            {
                Field = "name",
                Issue = "Название должно быть от 3 до 120 символов"
            });
        }
        
        if (request.Description?.Length > 500)
        {
            validationErrors.Add(new FieldError
            {
                Field = "description",
                Issue = "Описание должно быть не более 500 символов"
            });
        }
        
        if (string.IsNullOrWhiteSpace(request.DslExpression) || 
            request.DslExpression.Length < 3 || request.DslExpression.Length > 2000)
        {
            validationErrors.Add(new FieldError
            {
                Field = "dslExpression",
                Issue = "Выражение DSL должно быть от 3 до 2000 символов"
            });
        }
        
        if (request.Priority < 1)
        {
            validationErrors.Add(new FieldError
            {
                Field = "priority",
                Issue = "Приоритет должен быть не менее 1"
            });
        }
        
        if (validationErrors.Any())
        {
            throw new ValidationException("Ошибка валидации полей", validationErrors);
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
            );
        }
        
        try
        {
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(request.DslExpression);
            var parseResult = parser.Parse();
            
            if (!parseResult.IsValid)
            {
                // TODO: Лшгирование
            }
        }
        catch (Exception)
        {
            // TODO: Добавить че нибудь
        }
        
        var rule = new Models.FraudRule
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
        
        await _db.FraudRules.AddAsync(rule, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        
        return new FraudRuleDto
        {
            Id = rule.Id,
            Name = rule.Name,
            Description = rule.Description,
            DslExpression = rule.DslExpression,
            Enabled = rule.Enabled,
            Priority = rule.Priority,
            CreatedAt = rule.CreatedAt,
            UpdatedAt = rule.UpdatedAt
        };
    }
}