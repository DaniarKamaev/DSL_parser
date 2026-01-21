using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.GetCurrentUser;

public record GetCurrentUserRequest(
    Guid Id) : IRequest<UserDto>;