namespace PayFlow.Domain;


public enum PaymentStatus { Created, Pending, Verified, Settled, Failed, Reversed }

public sealed class Payment
{
    private Payment() { }

    public long Id { get; private set; }
    public Guid OrderId { get; private set; }
    public long Amount { get; private set; }            
    public PaymentStatus Status { get; private set; }
    public string? GatewayReference { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }


    public static Payment Create(Guid orderId,long amount)
    {
        if(amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));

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
        Ensure(PaymentStatus.Created);
        GatewayReference= gatewayReference;
        Status= PaymentStatus.Pending;
    }

    public void MarkVerified() { Ensure(PaymentStatus.Pending); Status= PaymentStatus.Verified; }
    public void MarkSettled() { Ensure(PaymentStatus.Verified); Status= PaymentStatus.Settled; }
    public void MarkFailed() { Ensure(PaymentStatus.Created,PaymentStatus.Pending); Status= PaymentStatus.Failed; }
    public void MarkReveresed() { Ensure(PaymentStatus.Verified); Status= PaymentStatus.Reversed; }

    private void Ensure(params PaymentStatus[] allowed)
    {
        if (!allowed.Contains(Status))
            throw new InvalidOperationException($"Invalid transition from {Status}.");
    }

}