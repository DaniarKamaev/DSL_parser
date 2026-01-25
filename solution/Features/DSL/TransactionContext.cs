using csharp.Features.DSL.DCLModels;
using csharp.Models;

namespace csharp.Features.DSL;

public class TransactionContext
{
    public required Transaction Transaction { get; set; }
    public required Models.User User { get; set; }
    
    public object? GetFieldValue(Field field)
    {
        return field switch
        {
            Field.Amount => Transaction.Amount,
            Field.Currency => Transaction.Currency,
            Field.MerchantId => Transaction.MerchantId,
            Field.IpAddress => Transaction.IpAddress,
            Field.DeviceId => Transaction.DeviceId,
            Field.UserAge => User?.Age,
            Field.UserRegion => User?.Region,
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };
    }
}