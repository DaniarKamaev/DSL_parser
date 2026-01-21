using System.ComponentModel.DataAnnotations;
using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.UpdateCurrentUser;

public record UpdateCurrentUserRequest(
    Guid UserId,
    [property: MinLength(2), MaxLength(200)] string FullName,
    [property: Range(18, 120)] int? Age,
    [property: MaxLength(32)] string? Region,
    [property: MaxLength(10)] string? Gender,
    [property: MaxLength(20)] string? MaritalStatus,
    bool? IsActive = null,
    string? Role = null) : IRequest<UserDto>;