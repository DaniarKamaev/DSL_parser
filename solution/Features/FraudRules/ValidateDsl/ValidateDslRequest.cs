using MediatR;
using csharp.Features.DSL;
using csharp.Features.DTO.DslDto;

namespace csharp.Features.FraudRules.ValidateDsl;

public class ValidateDslRequest : IRequest<DslValidateResponseDto>
{
    public string DslExpression { get; set; } = string.Empty;
}
