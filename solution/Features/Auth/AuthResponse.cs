using csharp.Features.DTO;

namespace csharp.Features.Auth.Register;

public record AuthResponse(
    string AccessToken,
    int ExpiresIn, 
    UserDto User);