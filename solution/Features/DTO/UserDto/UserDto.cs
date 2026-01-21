namespace csharp.Features.DTO;

public class UserDto
{
    public Guid Id { get; set; }
        
    public string Email { get; set; } = string.Empty;
        
    public string FullName { get; set; } = string.Empty;
        
    public string? Region { get; set; }
        
    public string? Gender { get; set; }
        
    public int? Age { get; set; }
        
    public string? MaritalStatus { get; set; }
        
    public string Role { get; set; } = string.Empty;
        
    public bool IsActive { get; set; }
        
    public DateTime? CreatedAt { get; set; }
        
    public DateTime? UpdatedAt { get; set; }
}