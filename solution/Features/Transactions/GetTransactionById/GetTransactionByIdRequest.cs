using csharp.Features.DTO.TransactionDto;
using MediatR;

namespace csharp.Features.Transactions.GetTransactionById;

public record GetTransactionByIdRequest : IRequest<TransactionDecisionDto>
{
    public required Guid Id { get; set; }
}