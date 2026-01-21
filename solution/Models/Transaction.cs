using System;
using System.Collections.Generic;

namespace csharp.Models;

public partial class Transaction
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? MerchantId { get; set; }

    public string? MerchantCategoryCode { get; set; }

    public DateTime TransactionTimestamp { get; set; }

    public string? IpAddress { get; set; }

    public string? DeviceId { get; set; }

    public string? Channel { get; set; }

    public string? Country { get; set; }

    public string? City { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public bool IsFraud { get; set; }

    public string? Metadata { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<TransactionRuleResult> TransactionRuleResults { get; set; } = new List<TransactionRuleResult>();

    public virtual User User { get; set; } = null!;
}
