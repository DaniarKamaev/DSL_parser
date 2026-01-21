using MediatR;

namespace csharp.Features.FraudRules.GetFraudRuleById;

public record GetFraudRuleByIdRequest : IRequest<FraudRuleDto>
{
    public required Guid Id { get; set; }
}