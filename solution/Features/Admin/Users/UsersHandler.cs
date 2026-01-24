using System.ComponentModel.DataAnnotations;
using csharp.Data;
using csharp.Exceptions;
using csharp.Features.Auth;
using csharp.Features.DTO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace csharp.Features.Admin.Users;

public class UsersHandler: IRequestHandler<UsersRequest, UsersResponse>
{
    private readonly AntifraudContext _db;
    private readonly IHttpContextAccessor  _httpContextAccessor;
    
    public UsersHandler(AntifraudContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }
    
    public async Task<UsersResponse> Handle(UsersRequest request, CancellationToken cancellationToken)
    {
        string role = AuthHelper.GetCurrentUserRole(_httpContextAccessor);
    
        if (role != "ADMIN")
        {
            var traceId = Guid.NewGuid().ToString();
            throw new ForbiddenException(
                message: "Недостаточно прав для выполнения операции",
                code: "FORBIDDEN",
                traceId: traceId,
                timestamp: DateTime.UtcNow,
                path: "/api/v1/users"
            );
        }
    
        // Используем значения по умолчанию, если не переданы
        var page = Math.Max(0, request.page);
        var size = Math.Max(1, Math.Min(100, request.size));
    
        var query = _db.Users.AsQueryable();

        var total = await query.CountAsync(cancellationToken);
        var skip = page * size;
    
        var items = await query
            .OrderBy(u => u.CreatedAt)
            .Skip(skip)
            .Take(size)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FullName = u.FullName ?? string.Empty,
                Region = u.Region,
                Gender = u.Gender,
                Age = u.Age,
                MaritalStatus = u.MaritalStatus,
                Role = u.Role ?? string.Empty,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt ?? DateTime.MinValue,
                UpdatedAt = u.UpdatedAt ?? DateTime.MinValue
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return new UsersResponse(
            items: items,
            total: total,
            page: page,
            size: size
        );
    }
}