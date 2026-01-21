using csharp.Features.DTO.TransactionDto;
using MediatR;

namespace csharp.Features.Transactions.GetTransactions;

public record GetTransactionsRequest : IRequest<PagedTransactionsDto>
{
    public Guid? UserId { get; set; }
    public string? Status { get; set; }
    public bool? IsFraud { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int Page { get; set; } = 0;
    public int Size { get; set; } = 20;
}