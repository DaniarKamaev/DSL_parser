using System.Text.Json.Serialization;
using csharp.Features.DTO.TransactionDto.Metadata;

namespace csharp.Features.DTO.TransactionDto;

public class TransactionDto
{
    public Guid Id { get; set; }
    
    public Guid UserId { get; set; }
    
    public decimal Amount { get; set; }
    
    public string Currency { get; set; } = string.Empty;
    
    public string Status { get; set; } = string.Empty;
    
    public string? MerchantId { get; set; }
    
    public string? MerchantCategoryCode { get; set; }
    
    public DateTime Timestamp { get; set; }
    
    public string? IpAddress { get; set; }
    
    public string? DeviceId { get; set; }
    
    public string? Channel { get; set; }
    
    public TransactionLocationDto? Location { get; set; }
    
    public bool IsFraud { get; set; }
    
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TransactionMetadata? Metadata { get; set; }
    
    public DateTime CreatedAt { get; set; }
}