using PayFlow.Application.Gateways;

namespace PayFlow.Infrastructure.Gateways.FakeBank;

public sealed class FakeBankGateway : IPaymentGateway
{
    public string Name => "FakeBank";

    public Task<GatewayTokenResult> CreateTokenAsync(long paymentId, long amount, CancellationToken cancellationToken)
    {
        var reference = $"FAKE-{paymentId}-{Guid.NewGuid():N}";
        return Task.FromResult(new GatewayTokenResult(reference, $"https://fake-bank.local/pay/{reference}"));
    }

    public Task ReverseAsync(string gatewayReference, CancellationToken cancellationToken)
    => Task.CompletedTask;

    public Task<GatewayVerifyResult> VerifyAsync(string gatewayReference, long expectedAmount, CancellationToken cancellationToken)
    => Task.FromResult(new GatewayVerifyResult(true, expectedAmount));
}
