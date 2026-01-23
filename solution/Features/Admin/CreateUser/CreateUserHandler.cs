using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.Auth.Register;
using csharp.Features.DTO;
using csharp.Features.DTO.ApiErrorDto;
using csharp.Features.FraudRules.CreateFraudRule;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Admin.CreateUser;

public class CreateUserHandler : IRequestHandler<CreateUserRequest, CreateUserResponse>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor _accessor;

    public CreateUserHandler(AntifraudContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _accessor = httpContextAccessor;
    }
    
    public async Task<CreateUserResponse> Handle(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var role = AuthHelper.GetCurrentUserRole(_accessor);
        
        if (role != "ADMIN")
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: Guid.NewGuid().ToString(),
                timestamp: DateTime.UtcNow,
                path: "/api/v1/users"
            );

        var userEmail = await _db.Users
            .FirstOrDefaultAsync(x => x.Email == request.Email, cancellationToken);
        
        if (userEmail != null)
            throw new ConflictException(
                message: "Пользователь с таким email уже существует",
                code: "EMAIL_ALREADY_EXISTS",
                traceId: Guid.NewGuid().ToString(),
                path: "/api/v1/users"
            );
        
        // Валидация полей
        var fieldErrors = new List<FieldError>();

        // Валидация роли
        if (request.Role != "ADMIN" && request.Role != "USER")
        {
            fieldErrors.Add(new FieldError
            {
                Field = "role",
                Issue = "Role must be either ADMIN or USER",
                RejectedValue = request.Role
            });
        }
        
        // Валидация пароля
        if (request.Password.Length < 8 || request.Password.Length > 72)
        {
            fieldErrors.Add(new FieldError
            {
                Field = "password",
                Issue = "Password must be between 8 and 72 characters",
                RejectedValue = request.Password
            });
        }
        
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.Password, @"^(?=.*[A-Za-z])(?=.*\d).+$"))
        {
            fieldErrors.Add(new FieldError
            {
                Field = "password",
                Issue = "Password must contain at least one letter and one digit",
                RejectedValue = request.Password
            });
        }
        
        // Валидация возраста
        if (request.Age < 18 || request.Age > 120)
        {
            fieldErrors.Add(new FieldError
            {
                Field = "age",
                Issue = "Age must be between 18 and 120",
                RejectedValue = request.Age
            });
        }
        
        // Валидация email
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 254)
        {
            fieldErrors.Add(new FieldError
            {
                Field = "email",
                Issue = "Email is required and must be max 254 characters",
                RejectedValue = request.Email
            });
        }
        
        // Валидация имени
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length < 2 || request.FullName.Length > 200)
        {
            fieldErrors.Add(new FieldError
            {
                Field = "fullName",
                Issue = "Full name must be between 2 and 200 characters",
                RejectedValue = request.FullName
            });
        }
        
        // Валидация региона (опционально, но если передано - проверяем длину)
        if (request.Region != null && request.Region.Length > 32)
        {
            fieldErrors.Add(new FieldError
            {
                Field = "region",
                Issue = "Region must be max 32 characters",
                RejectedValue = request.Region
            });
        }
        
        if (fieldErrors.Count > 0)
        {
            throw new ValidationException(
                message: "Некоторые поля не прошли валидацию",
                errors: fieldErrors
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
            Role = request.Role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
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