namespace Payflow.Contracts;

public sealed record ExpiredPayment(long PaymentId, string Reason);
public sealed record ReversePayment(long PaymentId, string Reason);
