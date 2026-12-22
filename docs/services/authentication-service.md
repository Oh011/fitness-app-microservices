# AuthenticationService

- **Status:** Active
- **Database:** `AuthenticationDb` (SQL Server)
- **Canonical ID:** `ApplicationUser.Id` (`long` / `bigint`)
- **Responsibilities:** Registration, email confirmation tokens, login with JWT & rotating refresh tokens, logout, password reset/change, and lockout after 5 failed attempts within 15 minutes.
- **Endpoints:** `/api/auth/*` (aliased at `/api/v1/auth/*` by `ApiGateway`).
- **Observability:** Serilog structured logging + `X-Correlation-Id` + `/health`, `/health/live`, `/health/ready`.
- **Tests:** `tests/AuthenticationService.Tests` (5 passing tests).
