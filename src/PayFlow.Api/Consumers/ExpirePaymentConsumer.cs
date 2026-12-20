using MassTransit;
using Payflow.Contracts;
using PayFlow.Application.Payments;
using PayFlow.Contracts;

namespace PayFlow.Api.Consumers;

public sealed class ExpirePaymentConsumer(PaymentLifecycleHandler handler, ILogger<ExpirePaymentConsumer> logger)
    : IConsumer<ExpirePayment>
{
    public async Task Consume(ConsumeContext<ExpirePayment> context)
    {
        var r = await handler.ExpireAsync(context.Message.PaymentId, context.CancellationToken);
        logger.LogInformation("ExpirePayment {PaymentId} ({Reason}): {Outcome}, status {Status}",
            context.Message.PaymentId, context.Message.Reason, r.Outcome, r.Status);
    }
}