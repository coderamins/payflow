namespace PayFlow.Application.Gateways;

public sealed record GatewayTokenResult(string GatewayReference, string RedirectUrl);
public sealed record GatewayVerifyResult(bool Success, long ReportedAmount);

public interface IPaymentGateway
{
    string Name {  get; }

    Task<GatewayTokenResult> CreateTokenAsync(long paymentId,long amount,CancellationToken cancellationToken);
    Task<GatewayVerifyResult> VerifyAsync(string gatewayReference, long expectedAmount, CancellationToken cancellationToken);
    Task SettleAsync(string gatewayReference, CancellationToken cancellationToken);
    Task ReverseAsync(string gatewayReference,CancellationToken cancellationToken);
}
