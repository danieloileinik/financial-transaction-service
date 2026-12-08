using FinancialTransactionService.Domain.Models;
using FinancialTransactionService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransactionService.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    internal const string TransactionDiscriminator = "TransactionType";
    internal const string PinHashProperty = "_pinHash";
    internal const string MoneyOperationKey = "PK_money_operations";

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<MoneyOperation> MoneyOperations => Set<MoneyOperation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("public");
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("accounts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).ValueGeneratedNever();
            entity.Property<bool>("IsDeleted");
            entity.HasQueryFilter(a => !EF.Property<bool>(a, "IsDeleted"));

            entity.Property(a => a.IsLocked);
            entity.Property<uint>("Version").IsRowVersion();

            entity
                .Property(a => a.Balance)
                .HasColumnName("Balance")
                .HasPrecision(18, 2)
                .HasConversion(b => b.Amount, a => Money.FromStorage(a));

            entity
                .Property<string?>(PinHashProperty)
                .HasColumnName("PinHash")
                .HasMaxLength(64)
                .IsRequired(false);
            entity
                .Property<PasswordHash?>("_password")
                .HasColumnName("PasswordHash")
                .IsRequired(false)
                .HasConversion(
                    h => h == null ? null : h.Value.Value,
                    v => v == null ? null : new PasswordHash(v)
                );
        });

        modelBuilder.Entity<MoneyOperation>(entity =>
        {
            entity.ToTable("money_operations");
            entity.HasKey(o => o.Id).HasName(MoneyOperationKey);
            entity.Property(o => o.Id).ValueGeneratedNever();
            entity.Property(o => o.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(o => o.Amount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("transactions");

            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).ValueGeneratedNever();

            entity.Property(t => t.AccountId);
            entity
                .Property(t => t.Timestamp)
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity
                .Property(t => t.Amount)
                .HasConversion(m => m.Amount, d => Money.FromStorage(d))
                .HasPrecision(18, 2);

            entity
                .HasDiscriminator<string>(TransactionDiscriminator)
                .HasValue<DepositTransaction>("Deposit")
                .HasValue<WithdrawTransaction>("Withdraw");

            entity.HasOne<MoneyOperation>().WithMany().HasForeignKey(t => t.OperationId);
            entity
                .HasIndex(t => new
                {
                    t.AccountId,
                    t.Timestamp,
                    t.Id,
                })
                .IsDescending(false, true, true);
        });
    }
}
