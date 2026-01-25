namespace csharp.Exceptions
{
    public class CastomException : Exception
    {
        public string Code { get; }
        public string TraceId { get; }
        public DateTime Timestamp { get; }
        public string Path { get; }
        
        public object? Details { get; set; }
        
        public CastomException(
            string code,
            string message,
            string traceId,
            DateTime timestamp,
            string path,
            object? details = null) : base(message)
        {
            Code = code;
            TraceId = traceId;
            Timestamp = timestamp;
            Path = path;
            Details =  details;
        }
    }
    public record ApiErrorResponse(
        string Code,
        string Message,
        string TraceId,
        DateTime Timestamp,
        string Path,
        object? Details = null);
}