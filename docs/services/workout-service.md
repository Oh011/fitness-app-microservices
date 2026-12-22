# WorkoutService

- **Status:** Active
- **Database:** `WorkoutDb` (SQL Server)
- **Responsibilities:** Workout catalog, exercises, workout plans, and idempotent workout session start (`POST /api/workouts/{id}/start` returns existing `InProgress` session when active).
- **Endpoints:** `/api/workouts/*`, `/api/workout-plans/*`, `/api/exercises/*`
- **Observability:** Serilog + `X-Correlation-Id` + `/health`, `/health/live`, `/health/ready`.
- **Tests:** `tests/WorkoutService.Tests` (2 passing tests).
- **Follow-up:** Migrate legacy `Guid UserId` to canonical `long` in a coordinated DB migration.
