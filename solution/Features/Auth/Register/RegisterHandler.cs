using csharp.Exceptions;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.FraudRules.CreateFraudRule;
using csharp.Data;
using csharp.Features.DTO;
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
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8 || request.Password.Length > 72)
        {
            throw new ValidationException("Пароль должен быть от 8 до 72 символов", new List<FieldError>
            {
                new FieldError
                {
                    Field = "password",
                    Issue = "Пароль должен быть от 8 до 72 символов"
                }
            });
        }
        
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.Password, @"^(?=.*[A-Za-z])(?=.*\d).+$"))
        {
            throw new ValidationException("Пароль должен содержать хотя бы 1 букву и 1 цифру", new List<FieldError>
            {
                new FieldError
                {
                    Field = "password",
                    Issue = "Пароль должен содержать хотя бы 1 букву и 1 цифру"
                }
            });
        }

        try
        {
            var existingUser = await _db.Users
                .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);
            
            if (existingUser != null)
            {
                throw new ConflictException(
                    message: "Пользователь с таким email уже существует",
                    code: "EMAIL_ALREADY_EXISTS",
                    traceId: Guid.NewGuid().ToString(),
                    path: "/api/v1/auth/register"
                );
            }
            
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
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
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
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            
            string token = AuthHelper.GenerateJwtToken(user, _configuration);

            await _db.Users.AddAsync(user, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return new AuthResponse(token, 60 * 60, userResponse);
        }
        catch (ConflictException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new Exception($"Ошибка при регистрации: {ex.Message}");
        }
    }
}