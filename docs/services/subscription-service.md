# SubscriptionService

- **Status:** Active (Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api`)
- **Database:** `SubscriptionDb` (SQL Server + EF Outbox + `ProcessedMessages`)
- **Endpoints:** `GET /api/v1/subscription/status/{userId}`, `POST /api/v1/subscription/upgrade`, `POST /api/v1/subscription/cancel`
- **Key Rules:** Idempotent Free ↔ Premium transitions; writes immutable `SubscriptionHistories` audit rows.
- **Events Published:** `SubscriptionUpgradedEvent`, `SubscriptionCancelledEvent`.
- **Events Consumed (Idempotent):** `UserRegisteredEvent`.
- **Tests:** `tests/SubscriptionService.Tests` (2 passing tests).
