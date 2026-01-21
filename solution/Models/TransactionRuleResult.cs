using System;
using System.Collections.Generic;

namespace csharp.Models;

public partial class TransactionRuleResult
{
    public Guid Id { get; set; }

    public Guid TransactionId { get; set; }

    public Guid RuleId { get; set; }

    public bool Matched { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual FraudRule Rule { get; set; } = null!;

    public virtual Transaction Transaction { get; set; } = null!;
}
