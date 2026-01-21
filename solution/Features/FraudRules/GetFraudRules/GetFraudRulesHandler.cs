using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.GetFraudRules;

public class GetFraudRulesHandler : IRequestHandler<GetFraudRulesRequest, List<FraudRuleDto>>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetFraudRulesHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<List<FraudRuleDto>> Handle(GetFraudRulesRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для просмотра правил",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/fraud-rules"
            );
        }
        
        var rules = await _db.FraudRules
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);
        
        return rules.Select(r => new FraudRuleDto
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            DslExpression = r.DslExpression,
            Enabled = r.Enabled,
            Priority = r.Priority,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        }).ToList();
    }
}