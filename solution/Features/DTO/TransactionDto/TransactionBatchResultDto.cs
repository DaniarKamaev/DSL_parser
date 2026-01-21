namespace csharp.Features.DTO.TransactionDto;

public class TransactionBatchResultDto
{
    public List<TransactionBatchResultItemDto> Items { get; set; } = new();
}