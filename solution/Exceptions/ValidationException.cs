using csharp.Features.DTO.ApiErrorDto;

namespace csharp.Features.FraudRules.CreateFraudRule;

public class ValidationException : Exception
{
    public List<FieldError> Errors { get; }
    
    public ValidationException(string message, List<FieldError> errors) : base(message)
    {
        Errors = errors;
    }
}