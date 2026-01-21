using csharp.Features.Auth.Register;
using MediatR;

namespace csharp.Features.Auth.Login;

public record LoginRequest(
    string Email,
    string Password) : IRequest<AuthResponse>;