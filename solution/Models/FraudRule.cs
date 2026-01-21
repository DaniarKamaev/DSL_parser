using System;
using System.Collections.Generic;

namespace csharp.Models;

public partial class FraudRule
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public string DslExpression { get; set; } = null!;

    public bool Enabled { get; set; }

    public int Priority { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<TransactionRuleResult> TransactionRuleResults { get; set; } = new List<TransactionRuleResult>();
}
