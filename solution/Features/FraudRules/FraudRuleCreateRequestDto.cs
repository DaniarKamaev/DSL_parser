namespace csharp.Features.FraudRules;

public class FraudRuleCreateRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DslExpression { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; } = 100;
}