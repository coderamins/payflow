using MassTransit;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace PayFlow.Notifications.Persistence;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<ReceivedPayment> ReceivedPayments => Set<ReceivedPayment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ReceivedPayment>(e =>
        {
            e.ToTable("received_payments");
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.PaymentId).ValueGeneratedNever();
        });

        b.AddInboxStateEntity();
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}