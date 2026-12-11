using MassTransit;
using PayFlow.Application.Gateways;
using PayFlow.Contracts;
using PayFlow.Domain;

namespace PayFlow.Application.Payments;

public sealed class CreatePaymentHandler(
    IPaymentStore payments,
    IPaymentGateway gateway,
    IPublishEndpoint publisher)
{
    public async Task<CreatePaymentResult> HandleAsync(CreatePaymentCommand command, CancellationToken ct)
    {
        var payment = Payment.Create(command.OrderId, command.Amount);
        await payments.AddAsync(payment, ct);
        await payments.SaveChangesAsync(ct);          // first save: the database assigns the bigint Id

        var token = await gateway.CreateTokenAsync(payment.Id, payment.Amount, ct);
        payment.MarkPending(token.GatewayReference);

        // With the bus outbox this does NOT talk to RabbitMQ: it only adds a row to the outbox table
        await publisher.Publish(
            new PaymentInitiated(payment.Id, payment.OrderId, payment.Amount, DateTime.UtcNow), ct);

        await payments.SaveChangesAsync(ct);          // one transaction: Pending state + outbox message

        return new CreatePaymentResult(payment.Id, payment.Status.ToString(), token.RedirectUrl);
    }
}