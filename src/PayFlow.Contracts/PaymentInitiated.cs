namespace PayFlow.Contracts;

public sealed record PaymentInitiated(long PaymentId, Guid OrderId, long Amount, DateTime OccurredAtUtc);
