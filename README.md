```mermaid
flowchart LR
	Client -->|POST /payments + Idempotency-Key | API
	API -->|1 tx:payment + outbox row| DB[PostgreSQL]
	Outbox[Masstransit bus outbox] -->|poll| DB
	Outbox -->|publish| MQ[[RbbitMQ]]
	MQ --> Consumer
	API -.->|token /verify| Gateway[Simulated gateway]
````