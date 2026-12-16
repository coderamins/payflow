namespace PayFlow.Domain;

public enum PaymentStatus { Created, Pending, Verified, Settled, Failed, Reversed }

public sealed class Payment
{
    private Payment() { }

    public long Id { get; private set; }
    public Guid OrderId { get; private set; }
    public long Amount { get; private set; }            // minor units
    public PaymentStatus Status { get; private set; }
    public string? GatewayReference { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public int Version { get; private set; }            // optimistic concurrency token

    public static Payment Create(Guid orderId, long amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        return new Payment
        {
            OrderId = orderId,
            Amount = amount,
            Status = PaymentStatus.Created,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void MarkPending(string gatewayReference)
    {
        Transition(PaymentStatus.Pending, PaymentStatus.Created);
        GatewayReference = gatewayReference;
    }

    public void MarkVerified() => Transition(PaymentStatus.Verified, PaymentStatus.Pending);
    public void MarkSettled() => Transition(PaymentStatus.Settled, PaymentStatus.Verified);
    public void MarkFailed() => Transition(PaymentStatus.Failed, PaymentStatus.Created, PaymentStatus.Pending);
    public void MarkReversed() => Transition(PaymentStatus.Reversed, PaymentStatus.Verified);

    private void Transition(PaymentStatus to, params PaymentStatus[] allowedFrom)
    {
        if (!allowedFrom.Contains(Status))
            throw new InvalidOperationException($"Invalid transition from {Status} to {to}.");
        Status = to;
        Version++;
    }
}