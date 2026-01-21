using MediatR;

namespace csharp.Features.FraudRules.GetFraudRules;

public record GetFraudRulesRequest : IRequest<List<FraudRuleDto>>;