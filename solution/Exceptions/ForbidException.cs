namespace csharp.Exceptions
{
    public record CustomErrorResponse(
        string Code,
        string Message,
        string TraceId,
        DateTime Timestamp,
        string Path
    );
}