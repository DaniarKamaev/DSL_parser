namespace csharp.Features.DTO;

public class ValidationFieldError
{
    public string Field { get; set; } = string.Empty;
    public string Issue { get; set; } = string.Empty;
    public object? RejectedValue { get; set; }
}
