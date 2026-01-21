namespace csharp.Exceptions;

public class UnauthorizedException : Exception
{
    public string Code { get; }
    public string TraceId { get; }
    public DateTime Timestamp { get; }
    public string Path { get; }
    
    public UnauthorizedException(
        string message = "Требуется аутентификация",
        string code = "UNAUTHORIZED",
        string? traceId = null,
        DateTime? timestamp = null,
        string? path = null)
        : base(message)
    {
        Code = code;
        TraceId = traceId ?? Guid.NewGuid().ToString();
        Timestamp = timestamp ?? DateTime.UtcNow;
        Path = path ?? string.Empty;
    }
}