using MassTransit;
using Microsoft.EntityFrameworkCore;
using PayFlow.Domain;

namespace PayFlow.Infrastructure.Persistence;

public sealed class PayFlowDbContext(DbContextOptions<PayFlowDbContext> options):DbContext(options)
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();


    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Payment>(e =>
        {
            e.ToTable("payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).UseIdentityByDefaultColumn().HasIdentityOptions(startValue: 100_000_000);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.GatewayReference).HasMaxLength(100);
            e.HasIndex(x => x.OrderId);
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        b.Entity<IdempotencyRecord>(e =>
        {
            e.ToTable("idempotency_records");
            e.HasKey(x => x.Key);
            e.Property(x => x.Key).HasMaxLength(100);
            e.Property(x => x.RequestHash).HasMaxLength(64);
        });

        b.AddInboxStateEntity();
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}
