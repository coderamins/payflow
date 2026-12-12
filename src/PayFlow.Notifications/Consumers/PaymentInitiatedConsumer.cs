using MassTransit;
using Microsoft.EntityFrameworkCore;
using PayFlow.Contracts;
using PayFlow.Notifications.Persistence;

namespace PayFlow.Notifications.Consumers;

public sealed class PaymentInitiatedConsumer(
    NotificationsDbContext db,
    ILogger<PaymentInitiatedConsumer> logger) : IConsumer<PaymentInitiated>
{
    public async Task Consume(ConsumeContext<PaymentInitiated> context)
    {
        var m = context.Message;

        // Demo hook only: lets us watch retries and the error queue.
        if (m.Amount == 666)
            throw new InvalidOperationException("Simulated failure for demo (amount 666).");

        // Business-level idempotency as a second line of defense behind the inbox.
        if (await db.ReceivedPayments.AnyAsync(x => x.PaymentId == m.PaymentId, context.CancellationToken))
        {
            logger.LogInformation("Payment {PaymentId} was already processed, skipping.", m.PaymentId);
            return;
        }

        db.ReceivedPayments.Add(new ReceivedPayment
        {
            PaymentId = m.PaymentId,
            OrderId = m.OrderId,
            Amount = m.Amount,
            ReceivedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation("Recorded payment {PaymentId} for order {OrderId}, amount {Amount}.",
            m.PaymentId, m.OrderId, m.Amount);
    }
}