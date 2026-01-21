namespace csharp.Features.DTO.TransactionDto;

public class TransactionBatchResultItemDto
{
    public int Index { get; set; }
    public TransactionDecisionDto? Decision { get; set; }
    public ApiErrorDto.ApiErrorDto? Error { get; set; }
}