namespace csharp.Exceptions;

public class ParseException : Exception
{
    public int Position { get; }
    public string? Near { get; }
    
    public ParseException(string message, int position, string? near = null) 
        : base(message)
    {
        Position = position;
        Near = near;
    }
}