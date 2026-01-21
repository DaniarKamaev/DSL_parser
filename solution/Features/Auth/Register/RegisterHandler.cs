using csharp.Data;
using csharp.Features.DTO;
using csharp.Models;
using csharp.Shared.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Auth.Register;

public class RegisterHandler : IRequestHandler<RegisterRequest, AuthResponse>
{
    private readonly AntifraudContext _db;
    private readonly IConfiguration _configuration;

    public RegisterHandler(AntifraudContext db,  IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }
    
    public async Task<AuthResponse> Handle(RegisterRequest request, CancellationToken cancellationToken)
    {
        try
        {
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
                Role = "USER",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var userResponse = new UserDto
            {
                Id = Id,
                Email = request.Email,
                FullName = request.FullName,
                Region = request.Region,
                Gender = request.Gender,
                Age = request.Age,
                MaritalStatus = request.MaritalStatus,
                Role = "USER",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            
            var existingUser = await _db.Users
                .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);
            if (existingUser != null)
            {
                throw new Exception("Пользователь с таким email уже существует");
            }
            
            string token = AuthHelper.GenerateJwtToken(user, _configuration);

            await _db.Users.AddAsync(user, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return new AuthResponse(token, 60 * 60, userResponse);
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }

    }
}