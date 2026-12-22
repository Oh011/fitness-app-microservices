# FCEService (Fitness Calculation Engine)

- **Status:** Active
- **Database:** `FCEDb` (SQL Server)
- **Responsibilities:** Captures weight, height, age, gender, goal, and activity level; calculates Mifflin-St Jeor BMR, TDEE, calorie targets, and status (`Weak ≤1800`, `Normal 1801–2500`, `Hard >2500`); assigns fitness plans.
- **Endpoints:** `/api/v1/fitness/*`
- **Observability:** Serilog + `X-Correlation-Id` + `/health`, `/health/live`, `/health/ready`.
- **Tests:** `tests/FCEService.Tests` (3 passing tests).
- **Follow-up:** Migrate legacy `int UserId` to canonical `long` in a coordinated DB migration.
