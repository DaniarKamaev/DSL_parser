using System.ComponentModel.DataAnnotations;
using MediatR;

namespace csharp.Features.Auth.Register;

public record RegisterRequest(
    [property: EmailAddress, MaxLength(254)] string Email,
    [property: MinLength(8), MaxLength(72), 
               RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$")] string Password,
    [property: MinLength(2), MaxLength(200)] string FullName,
    [property: MaxLength(32)] string? Region = null,
    [property: MaxLength(10)] string? Gender = null,
    [property: Range(18, 120)] int? Age = null,
    [property: MaxLength(20)] string? MaritalStatus = null) : IRequest<AuthResponse>;