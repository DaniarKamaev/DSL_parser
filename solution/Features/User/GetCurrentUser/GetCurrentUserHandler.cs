using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.User.GetCurrentUser;

public class GetCurrentUserHandler : IRequestHandler<GetCurrentUserRequest, UserDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetCurrentUserHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<UserDto> Handle(GetCurrentUserRequest request, CancellationToken cancellationToken)
    {
        Guid userId = AuthHelper.GetCurrentUserId(_accessor);
        string userRole = AuthHelper.GetCurrentUserRole(_accessor);

        if (userRole != "ADMIN" && request.Id != userId)
        {
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: $"/api/v1/users/{request.Id}"
            );
        }

        var userResponse = await _db.Users
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
    
        if (userResponse == null)
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: $"/api/v1/users/{request.Id}"
            );
    
        if (userRole != "ADMIN" && !userResponse.IsActive)
        {
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: $"/api/v1/users/{request.Id}"
            );
        }

        return new UserDto
        {
            Id = userResponse.Id,
            Email = userResponse.Email,
            FullName = userResponse.FullName,
            Region = userResponse.Region,
            Gender = userResponse.Gender,
            Age = userResponse.Age,
            MaritalStatus = userResponse.MaritalStatus,
            Role = userResponse.Role,
            IsActive = userResponse.IsActive,
            CreatedAt = userResponse.CreatedAt,
            UpdatedAt = userResponse.UpdatedAt,
        };
    }
}