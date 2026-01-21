using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.GetFraudRuleById;

public class GetFraudRuleByIdHandler : IRequestHandler<GetFraudRuleByIdRequest, FraudRuleDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetFraudRuleByIdHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<FraudRuleDto> Handle(GetFraudRuleByIdRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для просмотра правила",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: $"/api/v1/fraud-rules/{request.Id}"
            );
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