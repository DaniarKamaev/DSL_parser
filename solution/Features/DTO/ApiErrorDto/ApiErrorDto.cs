namespace csharp.Features.DTO.ApiErrorDto;

public class ApiErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TraceId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Path { get; set; } = string.Empty;
    public object? Details { get; set; }

    public ApiErrorDto() { }

    public ApiErrorDto(string code, string message, string traceId, DateTime timestamp, string path, object? details = null)
    {
        Code = code;
        Message = message;
        TraceId = traceId;
        Timestamp = timestamp;
        Path = path;
        Details = details;
    }
}