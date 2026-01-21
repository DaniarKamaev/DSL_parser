using MediatR;

namespace csharp.Features.FraudRules.DeleteFraudRule;

public record DeleteFraudRuleRequest : IRequest
{
    public required Guid Id { get; set; }
}
