# UserProfileService

- **Status:** Active (Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api`)
- **Database:** `UserProfileDb` + Redis cache (`profile:{userId}`, 15-min TTL)
- **Endpoints:** `GET|PUT /api/v1/profile`, `POST /api/v1/profile/picture` (JPG/PNG ≤ 5MB), `GET|PUT|PATCH /api/v1/settings`
- **Events Published:** `ProfileCompletedEvent` (once on first profile completion)
- **Events Consumed (Idempotent):** `UserRegisteredEvent`, `SubscriptionUpgradedEvent`, `SubscriptionCancelledEvent`
- **Tests:** `tests/UserProfileService.Tests` (11 passing tests).
