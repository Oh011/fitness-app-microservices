# NotificationService

- **Status:** Active (Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api`)
- **Database:** `NotificationDb` (SQL Server + EF Outbox + `ProcessedMessages`)
- **Endpoints:** `GET /api/v1/notifications?unreadOnly=false&page=1&pageSize=20`, `PUT /api/v1/notifications/{id}/read` (enforces ownership)
- **Events Consumed (Idempotent):** `AchievementEarnedEvent`, `SubscriptionUpgradedEvent`, `SubscriptionCancelledEvent`.
- **Tests:** `tests/NotificationService.Tests` (3 passing tests).
