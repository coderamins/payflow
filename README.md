```mermaid
flowchart LR
    Client -->|POST /payments| API[PayFlow.Api]
    API -->|one transaction: payment + outbox row| DB1[(payflow DB)]
    API -.->|create token| GW[Simulated gateway]
    DB1 -->|poll| OB[MassTransit bus outbox]
    OB -->|PaymentInitiated| MQ[[RabbitMQ]]
    MQ --> N[PayFlow.Notifications]
    N -->|inbox + business row, one transaction| DB2[(payflow_notifications DB)]
    MQ -.->|after retries fail| ERR[[payment-initiated_error]]
```

## Run locally

```bash
docker compose up -d
dotnet run --project src/PayFlow.Api
dotnet run --project src/PayFlow.Notifications   # in a second terminal
```

Databases and migrations are applied automatically in Development.
RabbitMQ management UI: http://localhost:15672 (dev-only credentials: payflow / payflow).


## Try it

```bash
curl -i -X POST http://localhost:<port>/api/v1/payments \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: demo-1" \
  -d '{"orderId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","amount":150000}'
```

Send the same request again: you get the same response with an `Idempotent-Replayed: true` header.
Same key with a different body returns 422.


## Failure scenarios you can try

| Scenario | What happens |
|---|---|
| Stop RabbitMQ, create a payment | API still returns 201; the event waits in the outbox table and is delivered when the broker is back |
| Stop `PayFlow.Notifications`, create payments | Messages queue up in `payment-initiated` and are processed when the service starts |
| Create a payment with `amount: 666` | Demo hook: the consumer fails, retries after 1s, 5s and 15s, then the message lands in `payment-initiated_error`; the API is unaffected |


## Design decisions

- **Idempotency:** the `Idempotency-Key` is backed by a database unique constraint, not an `if` in code, so concurrent retries cannot both win.
- **Transactional outbox:** the state change and the event are committed in one transaction (MassTransit EF Core bus outbox), so a broker outage cannot lose an event.
- **Idempotent consumer:** delivery is at-least-once. The consumer uses the MassTransit inbox plus a primary key on the business table.
- **Retry and error queue:** transient failures are retried; messages that keep failing go to `_error` so they do not block the queue.
- **MassTransit 8.5.x (Apache-2.0) is pinned on purpose:** v9 requires a commercial license.


## Status

| Phase | Status |
|---|---|
| Payment API with idempotency | ✅ |
| Transactional outbox (MassTransit + RabbitMQ) | ✅ |
| Consumer with inbox, retry and error queue | ✅ |
| Payment lifecycle saga | 🚧 |
| Tests (xUnit + Testcontainers) in CI | 🚧 |
| OpenTelemetry, Prometheus, Grafana | 🚧 |
| Kubernetes (kind) + Helm | 🚧 |
| Azure Service Bus emulator transport | 🚧 |

## Known limitations

- The gateway call happens outside the database transaction, so a crash can leave a payment in `Created`. A reconciliation worker is planned.
- The gateway is simulated; no real bank is involved.
- Credentials in `docker-compose.yml` and `appsettings` are for local development only.
- `amount: 666` is a deliberate demo hook in the consumer.

