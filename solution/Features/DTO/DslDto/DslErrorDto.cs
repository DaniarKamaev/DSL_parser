namespace csharp.Features.DTO.DslDto;

public class DslErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public int? Position { get; set; }
    public string? Near { get; set; }
}