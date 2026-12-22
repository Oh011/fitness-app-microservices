# NutritionService

- **Status:** Active
- **Database:** `NutritionDb` (SQL Server)
- **Responsibilities:** Meal catalog, meal details, meal plans, ±200 kcal plan matching, and personalized meal recommendations backed by synchronous resilient HTTP call to `FCEService` (Polly 3x exponential retry + 5-failure/30s circuit breaker + `X-Correlation-Id` forwarding).
- **Endpoints:** `/api/v1/nutrition/*`
- **Observability:** Serilog + `X-Correlation-Id` + `/health`, `/health/live`, `/health/ready`.
- **Tests:** `tests/NutritionService.Tests` (2 passing tests).
- **Follow-up:** Migrate legacy `int UserId` to canonical `long` in a coordinated DB migration.
