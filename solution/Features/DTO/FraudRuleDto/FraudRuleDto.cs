namespace csharp.Features.DTO.FraudRuleDto;

public class FraudRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string DslExpression { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public int Priority { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}