using MediatR;

namespace csharp.Features.FraudRules.CreateFraudRule;

public record CreateFraudRuleRequest : IRequest<FraudRuleDto>
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string DslExpression { get; set; }
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; } = 100;
}