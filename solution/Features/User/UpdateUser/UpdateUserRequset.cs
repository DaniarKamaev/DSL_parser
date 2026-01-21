using csharp.Features.DTO;
using MediatR;

namespace csharp.Features.User.UpdateUser;

public record UpdateUserRequset(
    string FullName,
    int Age,
    string Region,
    string Gender,
    string MaritalStatus) : IRequest<UserDto>;