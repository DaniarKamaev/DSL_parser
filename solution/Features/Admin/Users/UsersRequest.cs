using MediatR;

namespace csharp.Features.Admin.Users;

public record UsersRequest(
    int page = 0,
    int size = 20) : IRequest<UsersResponse>;