using csharp.Data;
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
            throw new Exception("Not found");
        
        if (!user.IsActive)
            throw new Exception("Not active");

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
            IsActive = true,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
        };
    }
}