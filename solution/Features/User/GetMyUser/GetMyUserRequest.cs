using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.GetMyUser;

public record GetMyUserRequest() : IRequest<UserDto>;