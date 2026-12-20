using MassTransit;
using Payflow.Contracts;
using PayFlow.Application.Payments;
using PayFlow.Contracts;

namespace PayFlow.Api.Consumers;

public sealed class ReversePaymentConsumer(PaymentLifecycleHandler handler, ILogger<ReversePaymentConsumer> logger)
    : IConsumer<ReversePayment>
{
    public async Task Consume(ConsumeContext<ReversePayment> context)
    {
        var r = await handler.ReverseAsync(context.Message.PaymentId, context.CancellationToken, context.Message.Reason);
        logger.LogInformation("ReversePayment {PaymentId} ({Reason}): {Outcome}, status {Status}",
            context.Message.PaymentId, context.Message.Reason, r.Outcome, r.Status);
    }
}