# Architecture

## 1. Service Boundaries

Each active microservice owns its database exclusively — no cross-service SQL joins, no shared tables. Communication happens strictly through HTTP APIs (routed at the gateway or direct internal resilient clients) and asynchronous integration events over RabbitMQ.

| Service | Responsibility | Data Store |
| :--- | :--- | :--- |
| `ApiGateway` | Edge routing (YARP), JWT validation, Redis sliding-window rate limiting, trusted header minting, health aggregation | Redis |
| `AuthenticationService` | Identities (`long UserId`), credentials, JWT & refresh token rotation, OTP, lockout | `AuthenticationDb` |
| `UserProfileService` | Profiles, avatars (JPG/PNG ≤5MB), PATCH settings, `IsPremiumCached` sync | `UserProfileDb` + Redis |
| `FCEService` | BMR/TDEE/calorie targets, fitness status (`Weak`/`Normal`/`Hard`), plan assignments | `FCEDb` |
| `WorkoutService` | Workout catalog, exercises, plans, idempotent active sessions | `WorkoutDb` |
| `ProgressTrackingService` | Workout logs, UTC streak tracking, weight entries (40–200kg), achievements | `ProgressTrackingDb` |
| `NutritionService` | Meals, nutrition facts, meal plans, FCE-matched recommendations | `NutritionDb` |
| `SubscriptionService` | Free/Premium state machine, audit history | `SubscriptionDb` |
| `NotificationService` | Per-user notification feed & read state | `NotificationDb` |
| `SmartCoachService` | **Deferred / Planned (v2)** | `SmartCoachDb` (reserved) |

---

## 2. Synchronous HTTP & Resilience

- `NutritionService` → `FCEService` via typed `HttpClient` (`IFceServiceClient`).
- Configured with `AddFitnessResilience()` from `Shared.Infrastructure`:
  - `CorrelationIdDelegatingHandler` forwards `X-Correlation-Id`.
  - Polly exponential retry: 3 attempts (`200ms * 2^attempt`).
  - Polly circuit breaker: opens after 5 consecutive transient failures for 30 seconds.

---

## 3. Asynchronous Messaging (RabbitMQ + MassTransit + EF Outbox)

Every service using persistence calls `AddFitnessMessaging<TDbContext>(...)` and `modelBuilder.ApplyMassTransitOutboxConfiguration()`:
- Outbox tables: `InboxState`, `OutboxMessage`, `OutboxState` (same SQL transaction as domain writes).
- Consumer idempotency table: `ProcessedMessages` (`PK: (EventId, ConsumerName)`).
- Retry policy: exponential retry (`3` attempts, `1s`–`10s`).
- Correlation IDs propagated automatically via `CorrelationIdPublishFilter`, `CorrelationIdSendFilter`, and `CorrelationIdConsumeFilter`.

---

## 4. Redis Strategy

- **Gateway rate limiting:** `rl:anon:{ip}` (`50/hr`), `rl:user:{tier}:{userId}` (`500/hr` Free, `2000/hr` Premium) evaluated atomically with a Lua sorted-set sliding window script.
- **Tier cache:** `sub:tier:{userId}` updated immediately by `ApiGateway` consumers on `SubscriptionUpgradedEvent` / `SubscriptionCancelledEvent` so quota changes take effect without re-login.
- **Profile cache:** `profile:{userId}` (15-min TTL, invalidated on profile update, picture upload, or subscription change).
- **OTP cooldown key:** `auth:otp:cooldown:{email}` (30-second window).

---

## 5. Gateway Request Pipeline

`CORS` → `CorrelationIdMiddleware` (`X-Correlation-Id`) → `SerilogRequestLogging` → `JwtBearer` (`401 AUTH_TOKEN_INVALID` on bad token) → `SlidingWindowRateLimitMiddleware` (`429 RATE_LIMIT_EXCEEDED` + `Retry-After`) → `TrustedIdentityHeadersMiddleware` (strips spoofed `X-User-*`, mints trusted headers from JWT + Redis tier cache) → `YARP Reverse Proxy`.

---

## 6. Known Alignment Note (Legacy Services)

While all new services (`UserProfileService`, `ProgressTrackingService`, `SubscriptionService`, `NotificationService`) and all event contracts in `src/Shared/Events/` strictly use canonical **`long UserId`**, legacy pre-existing schemas in `FCEService` (`int`), `NutritionService` (`int`), and `WorkoutService` (`Guid`) still retain their original ID types pending a coordinated EF Core migration.

---

## 7. DevOps Hand-off Guide

**Ports (local dev defaults in `ApiGateway/appsettings.Development.json`):**
- `ApiGateway`: `5000 → 8080`
- `AuthenticationService`: `5001`, `UserProfileService`: `5002`, `FCEService`: `5003`, `WorkoutService`: `5004`, `ProgressTrackingService`: `5005`, `NutritionService`: `5006`, `SubscriptionService`: `5007`, `NotificationService`: `5008`

**Required infrastructure:**
- SQL Server 2022 (`1433`) with databases: `AuthenticationDb`, `UserProfileDb`, `FCEDb`, `WorkoutDb`, `ProgressTrackingDb`, `NutritionDb`, `SubscriptionDb`, `NotificationDb`
- RabbitMQ (`5672`, management UI `15672`)
- Redis (`6379`)

**Required environment variables:** See `.env.example` at the repository root.

**Health endpoints:** Every service exposes `GET /health`, `GET /health/live`, and `GET /health/ready`. `ApiGateway` additionally exposes `GET /health/services` aggregating all 8 active downstreams.
