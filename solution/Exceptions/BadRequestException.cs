namespace csharp.Exceptions;

public class BadRequestException : Exception
{
    public string Code { get; }
    public string TraceId { get; }
    public DateTime Timestamp { get; }
    public string Path { get; }
    public object? Details { get; }
    
    public BadRequestException(string message, string code, string traceId, DateTime timestamp, string path, object details)
        : base(message)
    {
        Code = code;
        TraceId = traceId;
        Timestamp = timestamp;
        Path = path;
        Details = details;
    }
}