# Elevate Fitness App — Microservices Backend

A production-oriented **.NET 10** distributed backend built with **Clean Architecture**, **Database-per-Service (SQL Server)**, **YARP API Gateway**, **Redis sliding-window rate limiting**, **RabbitMQ + MassTransit + EF Core Transactional Outbox**, **Polly resilience**, **Serilog structured logging**, and **automated xUnit test coverage**.

> **Scope Note:** `SmartCoachService` (AI chat & cached home feed) is intentionally **Deferred / Planned (v2)** and is excluded from active gateway routing and messaging.

---

## Architecture Overview

```mermaid
flowchart LR
    Client([Mobile / Web Client]) --> GW[ApiGateway<br/>YARP · JWT · Redis RL]

    GW -->|/api/auth/* & /api/v1/auth/*| Auth[AuthenticationService]
    GW -->|/api/v1/profile/* & /api/v1/settings/*| Profile[UserProfileService]
    GW -->|/api/v1/fitness/*| FCE[FCEService]
    GW -->|/api/workouts/* · /api/workout-plans/* · /api/exercises/*| Workout[WorkoutService]
    GW -->|/api/v1/progress/*| Progress[ProgressTrackingService]
    GW -->|/api/v1/nutrition/*| Nutrition[NutritionService]
    GW -->|/api/v1/subscription/*| Sub[SubscriptionService]
    GW -->|/api/v1/notifications/*| Notify[NotificationService]

    Nutrition -->|Sync HTTP + Polly| FCE

    Auth -.-> MQ[(RabbitMQ / MassTransit<br/>EF Core Outbox)]
    Profile -.-> MQ
    Progress -.-> MQ
    Sub -.-> MQ
    MQ -.-> Profile
    MQ -.-> Notify
    MQ -.-> Sub
    MQ -.-> GW

    GW --- Redis[(Redis)]
    Profile --- Redis
```

---

## Services Matrix

| Service | Status | Responsibility | Data Store | Key Routes |
| :--- | :--- | :--- | :--- | :--- |
| **ApiGateway** | Active | YARP reverse proxy, JWT validation, Redis sliding-window rate limiting, correlation ID, aggregated `/health/services` | Redis | Entry edge (`:5000`) |
| **AuthenticationService** | Active | Registration, login, JWT/refresh rotation, lockout, email verification & password reset OTP | `AuthenticationDb` | `/api/auth/*`, `/api/v1/auth/*` |
| **UserProfileService** | Active | User profiles, JPG/PNG ≤5MB avatar upload, PATCH-style settings, Redis profile cache, `IsPremiumCached` sync | `UserProfileDb` + Redis | `/api/v1/profile/*`, `/api/v1/settings/*` |
| **FCEService** | Active | Fitness Calculation Engine: Mifflin-St Jeor BMR, TDEE, calorie targets, status classification, plan assignment | `FCEDb` | `/api/v1/fitness/*` |
| **WorkoutService** | Active | Workout catalog, exercises, plans, idempotent active session start | `WorkoutDb` | `/api/workouts/*`, `/api/workout-plans/*`, `/api/exercises/*` |
| **ProgressTrackingService** | Active | Workout logs, UTC streak tracking, weight tracking (40–200kg), achievement unlocks & event publishing | `ProgressTrackingDb` | `/api/v1/progress/*` |
| **NutritionService** | Active | Meal catalog, meal plans, calorie-matched recommendations via resilient HTTP call to FCE | `NutritionDb` | `/api/v1/nutrition/*` |
| **SubscriptionService** | Active | Free/Premium tiers, idempotent upgrade/cancel transitions, audit history, tier event publishing | `SubscriptionDb` | `/api/v1/subscription/*` |
| **NotificationService** | Active | Paginated user notifications, unread filtering, ownership-enforced mark-read, idempotent event consumers | `NotificationDb` | `/api/v1/notifications/*` |
| **SmartCoachService** | **Deferred / Planned (v2)** | AI coaching chat (5 msgs/day free tier) & cached home feed | `SmartCoachDb` (reserved) | Not routed |

---

## Tech Stack

- **Runtime & Web:** .NET 10, ASP.NET Core Web API, YARP Reverse Proxy 2.3
- **Persistence:** Entity Framework Core 10, SQL Server 2022 (Database-per-Service)
- **Messaging & Reliability:** RabbitMQ, MassTransit 8.5, EF Core Transactional Outbox, Idempotent Consumer (`ProcessedMessages` table), exponential retries
- **Caching & Rate Limiting:** Redis (`StackExchange.Redis`), Lua-evaluated sliding-window rate limiter (`Anonymous: 50/hr`, `Free: 500/hr`, `Premium: 2000/hr`), in-memory fallback
- **Resilience:** Polly retry + circuit breaker (`AddFitnessResilience`) on inter-service HTTP clients
- **Observability:** Serilog structured logging with `X-Correlation-Id` propagated across HTTP & MassTransit; `/health`, `/health/live`, `/health/ready`
- **Testing:** xUnit, FluentAssertions, Moq, EF Core InMemory

---

## Event-Driven Integration Map

All integration events in `src/Shared/Events/` implement `IIntegrationEvent` and use canonical **`long UserId`** matching `AuthenticationService`'s `ApplicationUser.Id`:

| Event | Producer | Consumers | Purpose |
| :--- | :--- | :--- | :--- |
| `UserRegisteredEvent` | `AuthenticationService` | `UserProfileService`, `SubscriptionService` | Provision default profile, settings & Free tier |
| `ProfileCompletedEvent` | `UserProfileService` | `FCEService` (target) | Signal initial profile onboarding complete |
| `WeightUpdatedEvent` | `ProgressTrackingService` | `FCEService` (target) | Trigger weight/metric recalculation |
| `SubscriptionUpgradedEvent` | `SubscriptionService` | `UserProfileService`, `NotificationService`, `ApiGateway` | Sync `IsPremiumCached`, notify user, upgrade Redis rate-limit quota immediately |
| `SubscriptionCancelledEvent` | `SubscriptionService` | `UserProfileService`, `NotificationService`, `ApiGateway` | Revert tier to Free, notify user, downgrade Redis quota |
| `AchievementEarnedEvent` | `ProgressTrackingService` | `NotificationService` | Persist & deliver achievement unlock notification |

---

## Quickstart

### 1. Configure Environment
```bash
cp .env.example .env
# Edit .env with strong local values for MSSQL_SA_PASSWORD, JWT_SECRET_KEY, and RABBITMQ_PASSWORD
```

### 2. Run Automated Tests
All 10 test projects (54 tests total) run standalone using EF Core InMemory and mocks — no external brokers required:
```bash
dotnet test FitnessApp.slnx
```

### 3. Run Containers
```bash
docker compose up --build
```
The API Gateway listens on `http://localhost:5000` (health snapshot: `GET /health/services`).

> **Note:** Check `docs/architecture.md#devops-hand-off-guide` for required RabbitMQ & Redis container wiring and environment variables.

---

## Test Summary

| Test Project | Passed | Scope |
| :--- | :---: | :--- |
| `Shared.Tests` | 11 | Event contracts, `long UserId`, `CacheKeys`, correlation middleware/handler, EF idempotency store |
| `ApiGateway.Tests` | 7 | Sliding-window rate limiting, Redis tier override on upgrade, trusted header stripping, consumers |
| `AuthenticationService.Tests` | 5 | Canonical `long` user ID, refresh token revocation, 5-attempt lockout rule |
| `FCEService.Tests` | 3 | Mifflin-St Jeor BMR (male/female), TDEE, calorie targets, Weak/Normal/Hard status |
| `WorkoutService.Tests` | 2 | Idempotent `StartWorkoutSession`, invalid category rejection |
| `NutritionService.Tests` | 2 | FCE calorie-target & min-protein filtering, ±200 kcal meal plan matching |
| `ProgressTrackingService.Tests` | 8 | 40–200kg weight validation, streak tracking, achievement unlocks & event publishing |
| `SubscriptionService.Tests` | 2 | Idempotent upgrade/cancel transitions, history audit, event publishing, idempotent consumer |
| `UserProfileService.Tests` | 11 | JPG/PNG ≤5MB avatar rules, one-time `ProfileCompletedEvent`, PATCH settings, idempotent consumers |
| `NotificationService.Tests` | 3 | Unread filtering, ownership enforcement on mark-read, idempotent consumers |
| **Total** | **54** | **0 failed · 0 skipped** |

---

## Documentation Index

- **[docs/SRS.md](docs/SRS.md)** — Software Requirements Specification
- **[docs/requirements.md](docs/requirements.md)** — Functional & Non-Functional Requirements
- **[docs/architecture.md](docs/architecture.md)** — Service boundaries, messaging, resilience, observability & DevOps hand-off
- **[docs/api-reference.md](docs/api-reference.md)** — REST endpoint catalog across all 8 active services
- **[docs/database-schemas.md](docs/database-schemas.md)** — Global ERD overview + per-service Mermaid ERDs
- **[docs/diagrams/01-architecture-and-communication.md](docs/diagrams/01-architecture-and-communication.md)** — System topology & sync/async map
- **[docs/diagrams/02-sequence-diagrams.md](docs/diagrams/02-sequence-diagrams.md)** — End-to-end Mermaid sequence diagrams
- **[docs/services/](docs/services/)** — Individual service specs (all 8 active services + Deferred v2 `SmartCoachService`)

---

## License

This project is licensed under the [MIT License](LICENSE).
