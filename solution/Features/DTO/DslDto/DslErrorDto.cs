namespace csharp.Features.DTO.DslDto;

public class DslErrorDto
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public int? Position { get; set; }
    public string? Near { get; set; }
}