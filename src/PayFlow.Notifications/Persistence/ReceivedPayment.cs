namespace PayFlow.Notifications.Persistence;

public sealed class ReceivedPayment
{
    public long PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public long Amount { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
}