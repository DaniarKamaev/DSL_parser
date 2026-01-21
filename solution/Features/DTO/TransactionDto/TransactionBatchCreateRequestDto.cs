namespace csharp.Features.DTO.TransactionDto;

public class TransactionBatchCreateRequestDto
{
    public List<TransactionCreateRequestDto> Items { get; set; } = new();
}

