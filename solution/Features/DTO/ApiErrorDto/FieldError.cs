namespace csharp.Features.DTO.ApiErrorDto;

public class FieldError
{
    public string Field { get; set; } = string.Empty;
    public string Issue { get; set; } = string.Empty;
    public object? RejectedValue { get; set; }
}