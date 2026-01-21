using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.DeleteUser;

public record DeleteUserRequest(
    Guid Id) : IRequest<UserDto>;