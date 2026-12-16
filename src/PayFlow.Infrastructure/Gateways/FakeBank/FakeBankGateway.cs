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

    // Demo hook: a payment of exactly 777 makes the simulated bank report a different amount.
    public Task<GatewayVerifyResult> VerifyAsync(string gatewayReference, long expectedAmount, CancellationToken ct)
    {
        var reported = expectedAmount == 777 ? expectedAmount - 1 : expectedAmount;
        return Task.FromResult(new GatewayVerifyResult(true, reported));
    }

    public Task SettleAsync(string gatewayReference, CancellationToken ct) => Task.CompletedTask;
}
