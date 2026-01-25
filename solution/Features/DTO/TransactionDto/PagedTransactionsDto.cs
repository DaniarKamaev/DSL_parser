namespace csharp.Features.DTO.TransactionDto;

public class PagedTransactionsDto
{
    public List<TransactionDto> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int Size { get; set; }
}
