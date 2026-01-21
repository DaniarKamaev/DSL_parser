using System;
using System.Collections.Generic;

namespace csharp.Models;

public partial class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string? Region { get; set; }

    public string? Gender { get; set; }

    public int? Age { get; set; }

    public string? MaritalStatus { get; set; }

    public string Role { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
