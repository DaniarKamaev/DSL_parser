using csharp.Data;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.User.GetCurrentUser;

public class GetCurrentUserHandler : IRequestHandler<GetCurrentUserRequest, UserDto>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;
    
    public GetCurrentUserHandler(AntifraudContext db,  IHttpContextAccessor accessor)
    {
        _db = db;
        _accessor = accessor;
    }
    
    public async Task<UserDto> Handle(GetCurrentUserRequest request, CancellationToken cancellationToken)
    {
        Guid userId = AuthHelper.GetCurrentUserId(_accessor);
        string userRole = AuthHelper.GetCurrentUserRole(_accessor);

        if (userRole == "ADMIN")
        {
            var userResponse = await _db.Users
                .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
            
            if (userResponse == null)
                throw new Exception("Not found");
            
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
                IsActive = true,
                CreatedAt = userResponse.CreatedAt,
                UpdatedAt = userResponse.UpdatedAt,
            };
        }
        else
        {
            if (request.Id != userId)
                throw new Exception("403 нет доступа");

            var userResponse = await _db.Users
                .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

            if (userResponse == null)
                throw new Exception("Not found");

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
}