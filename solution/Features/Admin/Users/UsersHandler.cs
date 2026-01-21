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
    
    public UsersHandler(AntifraudContext db,  IHttpContextAccessor httpContextAccessor)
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
            throw new CastomException(
                code: "FORBIDDEN",
                message: "Недостаточно прав для выполнения операции",
                traceId: traceId,
                timestamp: DateTime.UtcNow,
                path: "/api/v1/users"
            );
        }
        
        if (request.size < 1)
            throw new ArgumentException("Size must be greater than 0", nameof(request.size));
        
        
            
        if (request.size > 100)
            throw new ArgumentException("Size must be less than or equal to 100", nameof(request.size));
            
        if (request.page < 0)
            throw new ArgumentException("Page must be greater than or equal to 0", nameof(request.page)); //TODO: Later

        var query = _db.Users.AsQueryable();

        var total = await query.CountAsync(cancellationToken);
        var skip = request.page * request.size;
        
        var items = await query
            .OrderBy(u => u.Id)
            .Skip(skip)
            .Take(request.size)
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
            page: request.page,
            size: request.size
        );
    }
}