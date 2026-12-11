using MassTransit;
using PayFlow.Contracts;

namespace PayFlow.Api.Consumers;

public sealed class PaymentInitiatedLogger(ILogger<PaymentInitiatedLogger> logger) : 
    IConsumer<PaymentInitiated>
{
    public Task Consume(ConsumeContext<PaymentInitiated> context)
    {
        logger.LogInformation(
            "PaymentInitiated received: payment {PaymentId}, order {OrderId}, amount {Amount}",
            context.Message.PaymentId, context.Message.OrderId, context.Message.Amount);
        return Task.CompletedTask;
    }
}
