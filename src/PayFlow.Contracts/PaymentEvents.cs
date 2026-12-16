namespace Payflow.Contracts;

public sealed record PaymentVerified(long PaymentId, Guid OrderId, long Amount, DateTime OccurredAtUtc);
public sealed record PaymentFailed(long PaymentId, Guid OrderId, string Reason, DateTime OccurredAtUtc);
public sealed record PaymentSettled(long PaymentId, Guid OrderId, long Amount, DateTime OccurredAtUtc);
public sealed record PaymentReversed(long PaymentId, Guid OrderId, string Reason, DateTime OccurredAtUtc);
