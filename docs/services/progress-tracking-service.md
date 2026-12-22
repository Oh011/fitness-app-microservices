# ProgressTrackingService

- **Status:** Active (Clean Architecture: `Domain`, `Application`, `Infrastructure`, `Api`)
- **Database:** `ProgressTrackingDb` (SQL Server + EF Outbox + `ProcessedMessages`)
- **Endpoints:** `POST /api/v1/progress/workouts`, `POST /api/v1/progress/weight`, `GET /api/v1/progress`, `GET /api/v1/progress/{userId}`, `GET /api/v1/progress/weight-history/{userId}`, `GET /api/v1/progress/achievements`, `GET /api/v1/progress/stats/{userId}`
- **Key Rules:** Weight strictly constrained to `40–200 kg`; UTC streak tracking (same-day idempotent); achievement catalog (`FIRST_WORKOUT`, `WORKOUTS_5`, `WORKOUTS_10`, `STREAK_3`, `STREAK_7`).
- **Events Published:** `WeightUpdatedEvent`, `AchievementEarnedEvent`.
- **Tests:** `tests/ProgressTrackingService.Tests` (8 passing tests).
