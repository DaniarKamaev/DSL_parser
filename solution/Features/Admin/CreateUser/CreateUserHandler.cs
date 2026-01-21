using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.Auth.Register;
using csharp.Features.DTO;
using csharp.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Admin.CreateUser;

public class CreateUserHandler : IRequestHandler<CreateUserRequest, CreateUserResponse>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;

    public CreateUserHandler(AntifraudContext db,  IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _accessor = httpContextAccessor;
    }
    
    public async Task<CreateUserResponse> Handle(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var role = AuthHelper.GetCurrentUserRole(_accessor);
        var userEmail = await  _db.Users
            .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);
        
        if (role != "ADMIN")
            throw new CastomException(
                "FORBIDDEN",
                "Недостаточно прав для выполнения операции",
                $"{Guid.NewGuid()}",
                DateTime.Now,
                "/api/v1/users");

        if (userEmail != null)
            throw new Exception("Пользователь с таким email уже существует");
        
        Guid Id = Guid.NewGuid();
        string passwordHash = HashCreater.HashPassword(request.Password);

        var user = new Models.User
        {
            Id = Id,
            Email = request.Email,
            FullName = request.FullName,
            PasswordHash = passwordHash,
            Region = request.Region,
            Gender = request.Gender,
            Age = request.Age,
            MaritalStatus = request.MaritalStatus,
            Role = request.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var userResponse = new UserDto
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
            CreatedAt = user.CreatedAt ?? DateTime.UtcNow,
            UpdatedAt = user.UpdatedAt
        };
        
        await _db.Users.AddAsync(user, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return new CreateUserResponse(userResponse);
    }
}