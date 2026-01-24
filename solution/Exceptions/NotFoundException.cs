 namespace csharp.Exceptions;

public class NotFoundException : Exception
{
    public string Code { get; }
    public string TraceId { get; }
    public DateTime Timestamp { get; }
    public string Path { get; }
    public object? Details { get; }
    
    public NotFoundException(
        string message = "Ресурс не найден",
        string code = "NOT_FOUND",
        string? traceId = null,
        DateTime? timestamp = null,
        string? path = null,
        object? details = null)
        : base(message)
    {
        Code = code;
        TraceId = traceId ?? Guid.NewGuid().ToString();
        Timestamp = timestamp ?? DateTime.UtcNow;
        Path = path ?? string.Empty;
        Details = details;
    }
}