using MediatR;

namespace csharp.Features.Admin.Users;

public record UsersRequest(
    int page,
    int size) : IRequest<UsersResponse>;