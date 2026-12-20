using MassTransit;
using Payflow.Contracts;
using PayFlow.Application.Gateways;
using PayFlow.Contracts;
using PayFlow.Domain;

namespace PayFlow.Application.Payments;

public enum LifecycleOutcome { Done, AlreadyInState, NotFound, InvalidState }

public sealed record LifecycleResult(LifecycleOutcome Outcome, long PaymentId, string? Status);

public sealed class PaymentLifecycleHandler(
    IPaymentStore payments,
    IPaymentGateway gateway,
    IPublishEndpoint publisher)
{
    // Called when the user comes back from the bank.
    public async Task<LifecycleResult> HandleBankCallbackAsync(long id, bool bankReportedSuccess, CancellationToken ct)
    {
        var p = await payments.FindForUpdateAsync(id, ct);
        if (p is null) return NotFound(id);

        if (p.Status != PaymentStatus.Pending)
        {
            // A duplicate callback is harmless; a callback for a payment that never got a token is not.
            return p.Status == PaymentStatus.Created
                ? Result(LifecycleOutcome.InvalidState, p)
                : Result(LifecycleOutcome.AlreadyInState, p);
        }

        if (!bankReportedSuccess)
        {
            await FailAsync(p, "CanceledByUser", ct);
            return Result(LifecycleOutcome.Done, p);
        }

        // The callback parameters are untrusted: the server-to-server verify is the source of truth.
        var verify = await gateway.VerifyAsync(p.GatewayReference!, p.Amount, ct);

        if (!verify.Success)
        {
            await FailAsync(p, "BankVerificationFailed", ct);
        }
        else if (verify.ReportedAmount != p.Amount)
        {
            // Fail closed: the bank charged a different amount, so give the money back.
            await gateway.ReverseAsync(p.GatewayReference!, ct);
            await FailAsync(p, "AmountMismatch", ct);
        }
        else
        {
            p.MarkVerified();
            await publisher.Publish(new PaymentVerified(p.Id, p.OrderId, p.Amount, DateTime.UtcNow), ct);
            await payments.SaveChangesAsync(ct);
        }

        return Result(LifecycleOutcome.Done, p);
    }

    // Called by the consuming service after its own business checks succeeded.
    public async Task<LifecycleResult> SettleAsync(long id, CancellationToken ct)
    {
        var p = await payments.FindForUpdateAsync(id, ct);
        if (p is null) return NotFound(id);
        if (p.Status == PaymentStatus.Settled) return Result(LifecycleOutcome.AlreadyInState, p);
        if (p.Status != PaymentStatus.Verified) return Result(LifecycleOutcome.InvalidState, p);

        await gateway.SettleAsync(p.GatewayReference!, ct);
        p.MarkSettled();
        await publisher.Publish(new PaymentSettled(p.Id, p.OrderId, p.Amount, DateTime.UtcNow), ct);
        await payments.SaveChangesAsync(ct);
        return Result(LifecycleOutcome.Done, p);
    }

    // Called by the consuming service when its business checks failed.
    public async Task<LifecycleResult> ReverseAsync(long id, string reason, CancellationToken ct)
    {
        var p = await payments.FindForUpdateAsync(id, ct);
        if (p is null) return NotFound(id);
        if (p.Status == PaymentStatus.Reversed) return Result(LifecycleOutcome.AlreadyInState, p);
        if (p.Status != PaymentStatus.Verified) return Result(LifecycleOutcome.InvalidState, p);

        await gateway.ReverseAsync(p.GatewayReference!, ct);
        p.MarkReversed();
        await publisher.Publish(new PaymentReversed(p.Id, p.OrderId, reason, DateTime.UtcNow), ct);
        await payments.SaveChangesAsync(ct);
        return Result(LifecycleOutcome.Done, p);
    }

    // Called by the orchestrator when the user never came back from the bank.
    public async Task<LifecycleResult> ExpireAsync(long id, CancellationToken ct)
    {
        var p = await payments.FindForUpdateAsync(id, ct);
        if (p is null) return NotFound(id);

        // Only a payment that is still waiting for the bank can expire; anything else already moved on.
        if (p.Status is not (PaymentStatus.Created or PaymentStatus.Pending))
            return Result(LifecycleOutcome.AlreadyInState, p);

        await FailAsync(p, "Timeout", ct);
        return Result(LifecycleOutcome.Done, p);
    }

    private async Task FailAsync(Payment p, string reason, CancellationToken ct)
    {
        p.MarkFailed();
        await publisher.Publish(new PaymentFailed(p.Id, p.OrderId, reason, DateTime.UtcNow), ct);
        await payments.SaveChangesAsync(ct);
    }

    private static LifecycleResult Result(LifecycleOutcome outcome, Payment p) =>
        new(outcome, p.Id, p.Status.ToString());

    private static LifecycleResult NotFound(long id) => new(LifecycleOutcome.NotFound, id, null);
}