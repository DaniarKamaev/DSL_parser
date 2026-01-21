namespace csharp.Features.DTO.DslDto;

public class DslValidateResponseDto
{
    public bool IsValid { get; set; }
    public string? NormalizedExpression { get; set; }
    public List<DslErrorDto> Errors { get; set; } = new();
}


