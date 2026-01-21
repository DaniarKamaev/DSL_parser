using csharp.Features.DTO.FraudRuleDto;

namespace csharp.Features.DTO.TransactionDto;

public class TransactionDecisionDto
{
    public TransactionDto Transaction { get; set; } = null!;
    public List<FraudRuleEvaluationResultDto> RuleResults { get; set; } = new();
}