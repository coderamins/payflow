namespace PayFlow.Api.Contracts;

public sealed record CreatePaymentRequest(Guid OrderId, long Amount);