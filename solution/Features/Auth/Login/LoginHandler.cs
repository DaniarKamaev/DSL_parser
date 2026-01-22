using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth.Register;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Auth.Login;

public class LoginHandler : IRequestHandler<LoginRequest, AuthResponse>
{
    private readonly AntifraudContext _db;
    private readonly IConfiguration _configuration;
    
    public LoginHandler(AntifraudContext db,  IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<AuthResponse> Handle(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);
        
        if (user == null)
        {
            throw new UnauthorizedException(
                message: "Неверный email или пароль",
                code: "UNAUTHORIZED",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/auth/login"
            );
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException(
                message: "Пользователь деактивирован",
                code: "USER_INACTIVE",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/auth/login"
            );
        }
        
        bool isValidPassword = HashCreater.VerifyPassword(request.Password, user.PasswordHash);

        if (!isValidPassword)
        {
            throw new UnauthorizedException(
                message: "Неверный email или пароль",
                code: "UNAUTHORIZED",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/auth/login"
            );
        }
        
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
        
        string token = AuthHelper.GenerateJwtToken(user, _configuration);
        return new AuthResponse(token, 60 * 60, userResponse);
    }
}