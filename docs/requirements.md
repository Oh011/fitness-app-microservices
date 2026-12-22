# Functional & Non-Functional Requirements

## Functional Requirements

### FR-01: Authentication & Identity (`AuthenticationService`)
- Users can register, confirm email via OTP, login, refresh rotating tokens, logout, and reset forgotten passwords.
- Failed logins lock accounts after 5 attempts within 15 minutes (`AUTH_ACCOUNT_LOCKED`).
- OTP resend cooldown enforced (30 seconds, key `auth:otp:cooldown:{email}`).

### FR-02: User Profile & Settings (`UserProfileService`)
- Users can retrieve and update profile attributes (`DisplayName`, `Bio`, `Gender`, `DateOfBirth`, `HeightCm`, `WeightKg`).
- First profile completion publishes `ProfileCompletedEvent` once via transactional outbox.
- Profile pictures must be JPG/JPEG/PNG and ≤ 5 MB.
- Settings updates apply PATCH semantics (only non-null fields updated).
- `IsPremiumCached` and `SubscriptionTierCached` stay synced via `SubscriptionUpgradedEvent` / `SubscriptionCancelledEvent`.

### FR-03: Fitness Calculation Engine (`FCEService`)
- Computes Mifflin-St Jeor BMR (male `+5`, female `-161`), TDEE (`BMR × ActivityFactor`), calorie target by goal, and status (`≤1800 Weak`, `1801–2500 Normal`, `>2500 Hard`).
- Manages plan configs and user plan assignment history.

### FR-04: Workouts (`WorkoutService`)
- Supports paginated workout browsing, category/plan lookup, exercises, and workout plans.
- Starting a workout session is idempotent if an `InProgress` session already exists for that user and workout.

### FR-05: Progress Tracking (`ProgressTrackingService`)
- Logs completed workouts, increments totals, calculates UTC consecutive-day streaks (same-day workouts preserve streak; gaps reset current streak while preserving longest).
- Logs weight entries constrained to `40–200 kg` and publishes `WeightUpdatedEvent` with previous weight.
- Evaluates achievements (`FIRST_WORKOUT`, `WORKOUTS_5`, `WORKOUTS_10`, `STREAK_3`, `STREAK_7`) and publishes `AchievementEarnedEvent` once per badge.

### FR-06: Nutrition (`NutritionService`)
- Calls `FCEService` synchronously (with Polly retry + circuit breaker) to fetch calorie target.
- Filters recommended meals by `mealType`, `maxCalories`, `minProtein`, and user calorie target.
- Matches meal plans within `±200 kcal` tolerance.

### FR-07: Subscriptions (`SubscriptionService`)
- Supports `Free` and `Premium` tiers with idempotent upgrade and cancellation state transitions.
- Writes immutable `SubscriptionHistory` rows on every state change.
- Publishes `SubscriptionUpgradedEvent` and `SubscriptionCancelledEvent` atomically via outbox.

### FR-08: Notifications (`NotificationService`)
- Consumes `AchievementEarnedEvent`, `SubscriptionUpgradedEvent`, and `SubscriptionCancelledEvent` idempotently.
- Serves paginated notifications with `unreadOnly` filtering and unread count.
- Enforces resource ownership when marking a notification as read (`403 Forbidden` for other users).

---

## Non-Functional Requirements

- **NFR-01 Performance:** Redis caching for user profiles (`15 min`) and gateway tier lookups (`1 hr`) avoids hot-path DB calls.
- **NFR-02 Security:** No raw passwords, tokens, or secrets logged; spoofed identity headers stripped at gateway.
- **NFR-03 Availability:** In-memory rate-limit fallback keeps `ApiGateway` operational during transient Redis outages; Polly circuit breaker isolates slow FCE responses.
- **NFR-04 Observability:** `X-Correlation-Id` flows end-to-end across HTTP requests, outgoing `HttpClient` calls, and RabbitMQ/MassTransit messages.
- **NFR-05 Testability:** All 8 active services + `ApiGateway` + `Shared` have fast, deterministic unit test suites running without external infrastructure.
