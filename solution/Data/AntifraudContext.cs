using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using csharp.Models;

namespace csharp.Data;

public partial class AntifraudContext : DbContext
{
    public AntifraudContext(DbContextOptions<AntifraudContext> options)
        : base(options)
    {
    }

    public virtual DbSet<FraudRule> FraudRules { get; set; }

    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }

    public virtual DbSet<Transaction> Transactions { get; set; }

    public virtual DbSet<TransactionRuleResult> TransactionRuleResults { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("uuid-ossp");

        modelBuilder.Entity<FraudRule>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("fraud_rules_pkey");

            entity.ToTable("fraud_rules");

            entity.HasIndex(e => e.Name, "fraud_rules_name_key").IsUnique();

            entity.HasIndex(e => new { e.Enabled, e.Priority }, "idx_fraud_rules_enabled_priority");

            entity.HasIndex(e => e.Name, "idx_fraud_rules_name");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuid_generate_v4()")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("description");
            entity.Property(e => e.DslExpression)
                .HasMaxLength(2000)
                .HasColumnName("dsl_expression");
            entity.Property(e => e.Enabled)
                .HasDefaultValue(true)
                .HasColumnName("enabled");
            entity.Property(e => e.Name)
                .HasMaxLength(120)
                .HasColumnName("name");
            entity.Property(e => e.Priority)
                .HasDefaultValue(100)
                .HasColumnName("priority");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("refresh_tokens_pkey");

            entity.ToTable("refresh_tokens");

            entity.HasIndex(e => e.Token, "refresh_tokens_token_key").IsUnique();

            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuid_generate_v4()")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.ExpiresAt).HasColumnName("expires_at");
            entity.Property(e => e.Token)
                .HasMaxLength(512)
                .HasColumnName("token");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.RefreshTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("refresh_tokens_user_id_fkey");
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("transactions_pkey");

            entity.ToTable("transactions");

            entity.HasIndex(e => e.CreatedAt, "idx_transactions_created_at");

            entity.HasIndex(e => e.IsFraud, "idx_transactions_is_fraud");

            entity.HasIndex(e => e.Status, "idx_transactions_status");

            entity.HasIndex(e => e.TransactionTimestamp, "idx_transactions_timestamp");

            entity.HasIndex(e => e.UserId, "idx_transactions_user_id");

            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuid_generate_v4()")
                .HasColumnName("id");
            entity.Property(e => e.Amount)
                .HasPrecision(15, 2)
                .HasColumnName("amount");
            entity.Property(e => e.Channel)
                .HasMaxLength(10)
                .HasColumnName("channel");
            entity.Property(e => e.City)
                .HasMaxLength(128)
                .HasColumnName("city");
            entity.Property(e => e.Country)
                .HasMaxLength(2)
                .IsFixedLength()
                .HasColumnName("country");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.Currency)
                .HasMaxLength(3)
                .IsFixedLength()
                .HasColumnName("currency");
            entity.Property(e => e.DeviceId)
                .HasMaxLength(128)
                .HasColumnName("device_id");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(64)
                .HasColumnName("ip_address");
            entity.Property(e => e.IsFraud)
                .HasDefaultValue(false)
                .HasColumnName("is_fraud");
            entity.Property(e => e.Latitude)
                .HasPrecision(9, 6)
                .HasColumnName("latitude");
            entity.Property(e => e.Longitude)
                .HasPrecision(9, 6)
                .HasColumnName("longitude");
            entity.Property(e => e.MerchantCategoryCode)
                .HasMaxLength(4)
                .IsFixedLength()
                .HasColumnName("merchant_category_code");
            entity.Property(e => e.MerchantId)
                .HasMaxLength(64)
                .HasColumnName("merchant_id");
            entity.Property(e => e.Metadata)
                .HasColumnType("jsonb")
                .HasColumnName("metadata");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.TransactionTimestamp).HasColumnName("transaction_timestamp");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.Transactions)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("transactions_user_id_fkey");
        });

        modelBuilder.Entity<TransactionRuleResult>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("transaction_rule_results_pkey");

            entity.ToTable("transaction_rule_results");

            entity.HasIndex(e => e.Matched, "idx_transaction_rule_results_matched");

            entity.HasIndex(e => e.RuleId, "idx_transaction_rule_results_rule_id");

            entity.HasIndex(e => e.TransactionId, "idx_transaction_rule_results_transaction_id");

            entity.HasIndex(e => new { e.TransactionId, e.RuleId }, "transaction_rule_results_transaction_id_rule_id_key").IsUnique();

            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuid_generate_v4()")
                .HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Matched).HasColumnName("matched");
            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.TransactionId).HasColumnName("transaction_id");

            entity.HasOne(d => d.Rule).WithMany(p => p.TransactionRuleResults)
                .HasForeignKey(d => d.RuleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("transaction_rule_results_rule_id_fkey");

            entity.HasOne(d => d.Transaction).WithMany(p => p.TransactionRuleResults)
                .HasForeignKey(d => d.TransactionId)
                .HasConstraintName("transaction_rule_results_transaction_id_fkey");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "idx_users_email");

            entity.HasIndex(e => e.IsActive, "idx_users_is_active");

            entity.HasIndex(e => e.Role, "idx_users_role");

            entity.HasIndex(e => e.Email, "users_email_unique").IsUnique();

            entity.Property(e => e.Id)
                .HasDefaultValueSql("uuid_generate_v4()")
                .HasColumnName("id");
            entity.Property(e => e.Age).HasColumnName("age");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(254)
                .HasColumnName("email");
            entity.Property(e => e.FullName)
                .HasMaxLength(200)
                .HasColumnName("full_name");
            entity.Property(e => e.Gender)
                .HasMaxLength(10)
                .HasColumnName("gender");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.MaritalStatus)
                .HasMaxLength(20)
                .HasColumnName("marital_status");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.Region)
                .HasMaxLength(32)
                .HasColumnName("region");
            entity.Property(e => e.Role)
                .HasMaxLength(10)
                .HasDefaultValueSql("'USER'::character varying")
                .HasColumnName("role");
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updated_at");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
