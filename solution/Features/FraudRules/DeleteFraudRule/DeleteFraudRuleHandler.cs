using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.FraudRules.DeleteFraudRule;

public class DeleteFraudRuleHandler : IRequestHandler<DeleteFraudRuleRequest>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public DeleteFraudRuleHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task Handle(DeleteFraudRuleRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
        if (userRole != "ADMIN")
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для удаления правила",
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
        
        rule.Enabled = false;
        rule.UpdatedAt = DateTime.UtcNow;
        
        await _db.SaveChangesAsync(cancellationToken);
    }
}