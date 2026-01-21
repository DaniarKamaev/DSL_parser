using csharp.Features.DTO;
using csharp.Models;

namespace csharp.Features.Admin.Users;

public record UsersResponse(
    List<UserDto> items,
    int total,
    int page,
    int size);