using MediatR;

namespace csharp.Features.Admin.CreateUser;

public record CreateUserRequest(
    string Email,
    string Password,
    string FullName,
    string Region,
    string Gender,
    int Age,
    string MaritalStatus,
    string Role) : IRequest<CreateUserResponse>;