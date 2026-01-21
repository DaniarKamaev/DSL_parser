using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using csharp.Models;
using Microsoft.IdentityModel.Tokens;

namespace csharp.Features.Auth;

public static class AuthHelper
{
    public static string GenerateJwtToken(Models.User user, IConfiguration _configuration)
    {
        var jwtSettings = _configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    
    public static Guid GetCurrentUserId(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return Guid.Empty;
        
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (Guid.TryParse(userIdClaim, out Guid userId))
            return userId;

        return Guid.Empty;
    }
    public static string GetCurrentUserRole(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return string.Empty;

        var roleClaim = user.FindFirst("role") 
                        ?? user.FindFirst(ClaimTypes.Role) 
                        ?? user.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role");
    
        return roleClaim?.Value ?? string.Empty;
    }
    
    public static bool IsAdmin(IHttpContextAccessor httpContextAccessor)
    {
        return GetCurrentUserRole(httpContextAccessor) == "ADMIN";
    }

}