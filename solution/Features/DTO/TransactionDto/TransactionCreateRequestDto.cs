using System.ComponentModel.DataAnnotations;

namespace csharp.Features.DTO.TransactionDto;

public class TransactionCreateRequestDto
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    [Range(0.01, 999999999.99)]
    public decimal Amount { get; set; }
    
    [Required]
    [StringLength(3)]
    [RegularExpression("^[A-Z]{3}$")]
    public string Currency { get; set; } = string.Empty;
    
    [StringLength(64)]
    public string? MerchantId { get; set; }
    
    [StringLength(4)]
    [RegularExpression("^\\d{4}$")]
    public string? MerchantCategoryCode { get; set; }
    
    [Required]
    public DateTime Timestamp { get; set; }
    
    [StringLength(64)]
    public string? IpAddress { get; set; }
    
    [StringLength(128)]
    public string? DeviceId { get; set; }
    
    [RegularExpression("^(WEB|MOBILE|POS|OTHER)$")]
    public string? Channel { get; set; }
    
    public TransactionLocationDto? Location { get; set; }
    
    public string? Metadata { get; set; }
}
