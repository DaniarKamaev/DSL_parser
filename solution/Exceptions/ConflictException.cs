namespace csharp.Exceptions;

public class ConflictException : Exception
{
    public string Code { get; }
    public string TraceId { get; }
    public DateTime Timestamp { get; }
    public string Path { get; }
    
    public ConflictException(string message, string code, string traceId, string path)
        : base(message)
    {
        Code = code;
        TraceId = traceId;
        Timestamp = DateTime.UtcNow;
        Path = path;
    }
    
    public ConflictException(string message, string code, string traceId, DateTime timestamp, string path)
        : base(message)
    {
        Code = code;
        TraceId = traceId;
        Timestamp = timestamp;
        Path = path;
    }
}