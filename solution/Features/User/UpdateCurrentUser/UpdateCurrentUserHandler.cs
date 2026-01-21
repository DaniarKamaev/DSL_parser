using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.User.UpdateCurrentUser;

public class UpdateCurrentUserHandler : IRequestHandler<UpdateCurrentUserRequest, UserDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public UpdateCurrentUserHandler(AntifraudContext db,  IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<UserDto> Handle(UpdateCurrentUserRequest request, CancellationToken cancellationToken)
    {
        Guid userId = AuthHelper.GetCurrentUserId(_accessor);
        string userRole = AuthHelper.GetCurrentUserRole(_accessor);
        
        var httpContext = _accessor.HttpContext;
        if (httpContext == null)
            throw new Exception("HttpContext не доступен");

        var path = httpContext.Request.Path;
        var traceId = Guid.NewGuid().ToString();

        if (userRole != "ADMIN" && request.UserId != userId)
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: traceId,
                path: path);

        var user = await _db.Users
            .FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        
        if (user == null)
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: traceId,
                path: path);

        user.FullName = request.FullName;
        
        if (request.Age != null)
            user.Age = request.Age;
        
        if (request.Region != null)
            user.Region = request.Region;
        
        if (request.Gender != null)
            user.Gender = request.Gender;
        
        if (request.MaritalStatus != null)
            user.MaritalStatus = request.MaritalStatus;

        if (userRole == "ADMIN")
        {
            if (request.IsActive != null)
                user.IsActive = request.IsActive.Value;
            
            if (request.Role != null) 
                user.Role = request.Role;
        }
        else
        {
            if (request.IsActive != null)
                throw new ForbiddenException(
                    message: "USER не может менять поле IsActive",
                    code: "FORBIDDEN",
                    traceId: traceId,
                    path: path);
            
            if (request.Role != null)
                throw new ForbiddenException(
                    message: "USER не может менять поле Role",
                    code: "FORBIDDEN",
                    traceId: traceId,
                    path: path);
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        
        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Region = user.Region,
            Gender = user.Gender,
            Age = user.Age,
            MaritalStatus = user.MaritalStatus,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
        };
    }
}