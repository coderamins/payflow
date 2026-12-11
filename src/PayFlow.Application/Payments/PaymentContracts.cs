namespace PayFlow.Application.Payments;


public sealed record CreatePaymentCommand(Guid OrderId, long Amount);
public sealed record CreatePaymentResult(long PaymentId, string Status, string RedirectUrl);
public sealed record PaymentView(long Id, Guid OrderId, long Amount, string Status, string? GatewayStatus);