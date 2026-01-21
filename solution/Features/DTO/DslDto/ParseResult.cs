using csharp.Features.DSL;

namespace csharp.Features.DTO.DslDto;

public class ParseResult
{
    public ExpressionNode? Expression { get; set; }
    public List<DslError> Errors { get; set; } = new();
    public bool IsValid { get; set; }
    public string? NormalizedExpression { get; set; }
}