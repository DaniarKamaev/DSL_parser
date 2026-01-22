using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DSL;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.UpdateFraudRule;

public class UpdateFraudRuleHandler : IRequestHandler<UpdateFraudRuleRequest, FraudRuleDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    private readonly IServiceProvider _serviceProvider;
    
    public UpdateFraudRuleHandler(
        AntifraudContext db, 
        IHttpContextAccessor accessor,
        IServiceProvider serviceProvider)
    {
        _db = db;
        _accessor = accessor;
        _serviceProvider = serviceProvider;
    }
    
    public async Task<FraudRuleDto> Handle(UpdateFraudRuleRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для обновления правила",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/fraud-rules/{request.Id}"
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
        
        var rule = await _db.FraudRules
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);
        
        if (rule == null)
        {
            throw new NotFoundException(
                message: "Правило не найдено",
                code: "NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/fraud-rules/{request.Id}"
            );
        }
        
        if (rule.Name != request.Name)
        {
            var existingRule = await _db.FraudRules
                .FirstOrDefaultAsync(r => r.Name == request.Name && r.Id != request.Id, cancellationToken);
            
            if (existingRule != null)
            {
                throw new ConflictException(
                    message: "Правило с таким именем уже существует",
                    code: "RULE_NAME_ALREADY_EXISTS",
                    traceId: Guid.NewGuid().ToString(),
                    path: $"/api/v1/fraud-rules/{request.Id}"
                );
            }
        }
        
        try
        {
            var dslParserFactory = _serviceProvider.GetRequiredService<Func<string, DslParser>>();
            var parser = dslParserFactory(request.DslExpression);
            var parseResult = parser.Parse();
            if (!parseResult.IsValid)
            {
                // добавить логирование
            }
        }
        catch (Exception)
        {
            // TODO: Ченибудь логировать
        }
        
        rule.Name = request.Name;
        rule.Description = request.Description;
        rule.DslExpression = request.DslExpression;
        rule.Enabled = request.Enabled;
        rule.Priority = request.Priority;
        rule.UpdatedAt = DateTime.UtcNow;
        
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