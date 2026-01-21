using MediatR;

namespace csharp.Features.FraudRules.UpdateFraudRule;

public record UpdateFraudRuleRequest : IRequest<FraudRuleDto>
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public required string DslExpression { get; set; }
    public required bool Enabled { get; set; }
    public required int Priority { get; set; }
}