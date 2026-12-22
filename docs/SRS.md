# Software Requirements Specification (SRS) — Elevate Fitness App

## 1. Purpose & Scope

This specification defines the functional, non-functional, interface, and reliability requirements for the **Elevate Fitness App** microservices backend implemented in **.NET 10**.

**In Scope (Active — v1):**
1. `ApiGateway` (YARP Reverse Proxy + Redis Rate Limiting)
2. `AuthenticationService` (Identity, JWT, OTP, Lockout)
3. `UserProfileService` (Profiles, Avatars, Settings, Cached Tier)
4. `FCEService` (Fitness Calculation Engine: BMR, TDEE, Calorie Target, Plan Configs)
5. `WorkoutService` (Workouts, Plans, Exercises, Idempotent Sessions)
6. `ProgressTrackingService` (Workout Logs, Streaks, Weight 40–200kg, Achievements)
7. `NutritionService` (Meals, Meal Plans, FCE-Driven Recommendations)
8. `SubscriptionService` (Free/Premium Tiers, Upgrades, Cancellations, Audit History)
9. `NotificationService` (Notifications Feed, Mark Read, Event-Driven Delivery)

**Out of Scope / Deferred (v2):**
- `SmartCoachService` (AI Chat with 5 msgs/24h free quota, 30-min cached home feed)

---

## 2. Canonical Data Conventions

- **Canonical User Identifier:** `long` (`bigint` in SQL Server), matching `AuthenticationService`'s `ApplicationUser.Id`.
- **Standard API Envelope:** All new endpoints return `ApiResponse<T>` (`success`, `statusCode`, `message`, `data`, `errors`, `timeStap`).
- **Correlation Tracking:** Every HTTP request and MassTransit message carries `X-Correlation-Id`.
- **Error Codes:** `AUTH_TOKEN_INVALID`, `AUTH_ACCOUNT_LOCKED`, `AUTH_OTP_COOLDOWN`, `SRV_SERVICE_UNAVAILABLE`, `RATE_LIMIT_EXCEEDED`, `VALIDATION_FAILED`, `NOT_FOUND`, `CONFLICT`, `FORBIDDEN`.

---

## 3. Functional Summary

| Epic | Service | Primary Capabilities |
| :--- | :--- | :--- |
| Epic 1 | `AuthenticationService` | Register, login, refresh token rotation, logout, forgot/reset password, email confirmation OTP, 5-attempt lockout |
| Epic 2 | `UserProfileService` | Get/update profile, JPG/PNG ≤5MB avatar upload, PATCH-style settings, `IsPremiumCached` sync, Redis cache |
| Epic 3 | `FCEService` | Weight/goal/activity capture, Mifflin-St Jeor BMR/TDEE/calorie calculation, status classification, plan assignment |
| Epic 4 | `WorkoutService` | Browse/filter workouts, workout plans, exercises, idempotent active session start |
| Epic 5 | `ProgressTrackingService` | Log completed workouts, update UTC streaks, log weight (40–200kg), unlock achievements, publish events |
| Epic 6 | `NutritionService` | Meal detail, meal plans, calorie-range matching (±200 kcal), FCE-backed personalized recommendations |
| Epic 8 | `SubscriptionService` | Status lookup, idempotent Free→Premium upgrade, cancellation to Free, audit history, publish tier events |
| Epic 9 | `NotificationService` | Paginated notifications, unread filter, ownership-enforced mark-read, consume achievement & subscription events |
| Epic 7 | `SmartCoachService` | **Deferred / Planned (v2)** |

---

## 4. Non-Functional Requirements

| Category | Requirement | Implementation |
| :--- | :--- | :--- |
| **Security** | Bearer JWT validated at gateway & services; spoofed `X-User-*` headers stripped | `JwtBearer` + `TrustedIdentityHeadersMiddleware` |
| **Rate Limiting** | Anonymous: `50/hr`, Free: `500/hr`, Premium: `2000/hr` | Lua-scripted Redis sorted-set sliding window with in-memory fallback |
| **Reliability** | At-least-once event delivery with effectively-once consumer side effects | MassTransit + EF Core Transactional Outbox + `ProcessedMessages` table |
| **Resilience** | Protect sync HTTP calls (`Nutrition -> FCE`) from transient failures | Polly exponential retry (3x) + circuit breaker (5 failures / 30s break) |
| **Observability** | Structured logs with correlation IDs; no secrets/passwords logged | Serilog + `CorrelationIdMiddleware` + `CorrelationIdDelegatingHandler` + MassTransit filters |
| **Health Probes** | Liveness & readiness endpoints on every service | `/health`, `/health/live`, `/health/ready`, gateway `/health/services` |
| **Data Isolation** | Strict Database-per-Service; zero cross-database SQL joins | 8 active isolated SQL Server databases |
| **Secrets Hygiene** | No hardcoded production secrets in source | `.env.example` template & empty `SecretKey` defaults |
