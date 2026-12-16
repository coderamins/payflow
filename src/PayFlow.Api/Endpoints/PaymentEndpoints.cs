using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.Contracts;
using PayFlow.Application.Idempotency;
using PayFlow.Application.Payments;

namespace PayFlow.Api.Endpoints;

public static class PaymentEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/payments", CreatePayment);
        app.MapGet("/api/v1/payments/{id:long}", GetPayment);
        app.MapPost("/api/v1/payments/{id:long}/bank-callback", BankCallback);
        app.MapPost("/api/v1/payments/{id:long}/settle", Settle);
        app.MapPost("/api/v1/payments/{id:long}/reverse", Reverse);
    }

    private static async Task<IResult> CreatePayment(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CreatePaymentRequest request,
        CreatePaymentHandler handler,
        IIdempotencyStore store,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 100)
            return Results.Problem("A valid Idempotency-Key header (max 100 chars) is required.", statusCode: 400);

        if (request.Amount <= 0)
            return Results.Problem("Amount must be greater than zero.", statusCode: 400);

        var hash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request, Json))));

        var begin = await store.BeginAsync(idempotencyKey, hash, ct);
        switch (begin.Outcome)
        {
            case BeginOutcome.HashMismatch:
                return Results.Problem("This Idempotency-Key was already used with a different request.", statusCode: 422);
            case BeginOutcome.InProgress:
                return Results.Problem("A request with this Idempotency-Key is still being processed.", statusCode: 409);
            case BeginOutcome.Replay:
                return new RawJsonResult(begin.Response!.StatusCode, begin.Response.Body, replayed: true);
        }

        try
        {
            var result = await handler.HandleAsync(new CreatePaymentCommand(request.OrderId, request.Amount), ct);
            var body = JsonSerializer.Serialize(result, Json);
            await store.CompleteAsync(idempotencyKey, StatusCodes.Status201Created, body, ct);
            return new RawJsonResult(StatusCodes.Status201Created, body);
        }
        catch
        {
            await store.AbandonAsync(idempotencyKey, CancellationToken.None);
            throw;
        }
    }

    private static Task<IResult> BankCallback(
    long id, BankCallbackRequest request, PaymentLifecycleHandler handler, CancellationToken ct) =>
    Execute(() => handler.HandleBankCallbackAsync(id, request.Success, ct));

    private static Task<IResult> Settle(long id, PaymentLifecycleHandler handler, CancellationToken ct) =>
        Execute(() => handler.SettleAsync(id, ct));

    private static Task<IResult> Reverse(long id, PaymentLifecycleHandler handler, CancellationToken ct) =>
        Execute(() => handler.ReverseAsync(id, ct));

    private static async Task<IResult> Execute(Func<Task<LifecycleResult>> action)
    {
        try
        {
            var r = await action();
            return r.Outcome switch
            {
                LifecycleOutcome.NotFound => Results.NotFound(),
                LifecycleOutcome.InvalidState => Results.Problem(
                    $"Operation is not allowed while the payment is {r.Status}.", statusCode: 409),
                _ => Results.Ok(new
                {
                    paymentId = r.PaymentId,
                    status = r.Status,
                    alreadyProcessed = r.Outcome == LifecycleOutcome.AlreadyInState
                })
            };
        }
        catch (ConcurrencyConflictException)
        {
            return Results.Problem("The payment was modified by another request. Retry.", statusCode: 409);
        }
    }

    private static async Task<IResult> GetPayment(long id, IPaymentStore payments, CancellationToken ct)
    {
        var p = await payments.FindAsync(id, ct);
        return p is null
            ? Results.NotFound()
            : Results.Ok(new PaymentView(p.Id, p.OrderId, p.Amount, p.Status.ToString(), p.GatewayReference));
    }
}