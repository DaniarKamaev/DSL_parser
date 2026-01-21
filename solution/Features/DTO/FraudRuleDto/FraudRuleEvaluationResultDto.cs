namespace csharp.Features.DTO.FraudRuleDto;

public class FraudRuleEvaluationResultDto
{
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool Enabled { get; set; }
    public bool Matched { get; set; }
    public string? Description { get; set; }
}
