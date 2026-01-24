using System.ComponentModel.DataAnnotations;
using csharp.Features.DTO.TransactionDto.Metadata;

namespace csharp.Features.DTO.TransactionDto;

public class TransactionCreateRequestDto
{ 
    public Guid UserId { get; set; }
    
    [Required(ErrorMessage = "amount is required")]
    [Range(0.01, 999999999.99, ErrorMessage = "amount must be >= 0.01 and <= 999999999.99")]
    public decimal Amount { get; set; }
    
    [Required(ErrorMessage = "currency is required")]
    [StringLength(3, MinimumLength = 3, ErrorMessage = "currency must be 3 characters")]
    [RegularExpression("^[A-Z]{3}$", ErrorMessage = "currency must be uppercase letters")]
    public string Currency { get; set; } = string.Empty;
    
    [StringLength(64, ErrorMessage = "merchantId must not exceed 64 characters")]
    public string? MerchantId { get; set; }
    
    [StringLength(4, MinimumLength = 4, ErrorMessage = "merchantCategoryCode must be 4 characters")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "merchantCategoryCode must be 4 digits")]
    public string? MerchantCategoryCode { get; set; }
    
    [Required(ErrorMessage = "timestamp is required")]
    public DateTime Timestamp { get; set; }
    
    [StringLength(64, ErrorMessage = "ipAddress must not exceed 64 characters")]
    public string? IpAddress { get; set; }
    
    [StringLength(128, ErrorMessage = "deviceId must not exceed 128 characters")]
    public string? DeviceId { get; set; }
    
    [RegularExpression("^(WEB|MOBILE|POS|OTHER)$", ErrorMessage = "channel must be WEB, MOBILE, POS or OTHER")]
    public string? Channel { get; set; }
    
    public TransactionLocationDto? Location { get; set; }
    
    public TransactionMetadata? Metadata { get; set; }
}
