namespace csharp.Features.DTO;

public class ValidationErrorResponse
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TraceId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Path { get; set; } = string.Empty;
    public List<ValidationFieldError> FieldErrors { get; set; } = new();
}