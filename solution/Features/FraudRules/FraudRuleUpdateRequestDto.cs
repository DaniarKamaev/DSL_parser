namespace csharp.Features.FraudRules;

public class FraudRuleUpdateRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DslExpression { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public int Priority { get; set; }
}