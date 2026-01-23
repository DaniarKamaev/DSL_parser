using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using MediatR.Wrappers;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.User.DeleteUser;

public class DeleteUserHandler : IRequestHandler<DeleteUserRequest, UserDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public DeleteUserHandler(AntifraudContext db,  IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<UserDto?> Handle(DeleteUserRequest request, CancellationToken cancellationToken)
    {
        var userRole = AuthHelper.GetCurrentUserRole(_accessor);
    
        var httpContext = _accessor.HttpContext;
        if (httpContext == null)
            throw new Exception("HttpContext не доступен");

        var path = httpContext.Request.Path;
        var traceId = Guid.NewGuid().ToString();

        if (userRole == "ADMIN")
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

            if (user == null)
                throw new NotFoundException(
                    message: "Пользователь не найден",
                    code: "USER_NOT_FOUND",
                    traceId: traceId,
                    path: path.ToString());
        
            if (!user.IsActive)
                return null;
        
            user.IsActive = false;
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
        else
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: traceId,
                timestamp: DateTime.UtcNow,
                path: path.ToString());
        }
    }
}