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