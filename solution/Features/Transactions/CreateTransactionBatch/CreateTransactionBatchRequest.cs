using csharp.Features.DTO.TransactionDto;
using MediatR;

namespace csharp.Features.Transactions.CreateTransactionBatch;

public record CreateTransactionBatchRequest : IRequest<TransactionBatchResultDto>
{
    public required List<TransactionCreateRequestDto> Items { get; set; }
}
