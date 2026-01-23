using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.User.GetMyUser;

public class GetMyUserHandler : IRequestHandler<GetMyUserRequest, UserDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;

    public GetMyUserHandler(AntifraudContext db, IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<UserDto> Handle(GetMyUserRequest request, CancellationToken cancellationToken)
    {
        Guid userId = AuthHelper.GetCurrentUserId(_accessor);
    
        var user = await _db.Users
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user == null)
            throw new NotFoundException(
                message: "Пользователь не найден",
                code: "USER_NOT_FOUND",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: "/api/v1/users/me"
            );
    
        if (!user.IsActive)
            throw new UnauthorizedException(
                code: "USER_INACTIVE",
                message: "Пользователь деактивирован",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: "/api/v1/users/me"
            );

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