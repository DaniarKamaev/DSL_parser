using csharp.Features.DTO.TransactionDto;
using csharp.Features.DTO.TransactionDto.Metadata;
using MediatR;

namespace csharp.Features.Transactions.CreateTransaction;

public class CreateTransactionRequest : IRequest<TransactionDecisionDto>
{
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? MerchantId { get; set; }
    public string? MerchantCategoryCode { get; set; }
    public DateTime Timestamp { get; set; }
    public string? IpAddress { get; set; }
    public string? DeviceId { get; set; }
    public string? Channel { get; set; }
    public TransactionLocationDto? Location { get; set; }
    public TransactionMetadata? Metadata { get; set; }
}
