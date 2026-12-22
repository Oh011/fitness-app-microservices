# API Reference (via ApiGateway `:5000`)

All protected routes require `Authorization: Bearer <jwt>`. Invalid tokens return `401` with `errorCode: "AUTH_TOKEN_INVALID"`. Rate-limited requests return `429` with `Retry-After` and `errorCode: "RATE_LIMIT_EXCEEDED"`.

## ApiGateway Health
- `GET /health` — Self + Redis + MassTransit readiness JSON
- `GET /health/live` — Liveness probe
- `GET /health/ready` — Dependency readiness probe
- `GET /health/services` — Aggregated health snapshot across all 8 active services

## AuthenticationService (`/api/auth` & `/api/v1/auth`)
- `POST /api/v1/auth/register`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh-token`
- `POST /api/v1/auth/logout`
- `POST /api/v1/auth/forgot-password`
- `POST /api/v1/auth/verify-otp`
- `POST /api/v1/auth/reset-password`
- `POST /api/v1/auth/change-password`

## UserProfileService (`/api/v1/profile`, `/api/v1/settings`)
- `GET /api/v1/profile` — Get authenticated user's profile (Redis cached)
- `PUT /api/v1/profile` — Create/update profile (emits `ProfileCompletedEvent` on first completion)
- `POST /api/v1/profile/picture` — Upload JPG/PNG ≤ 5 MB multipart image
- `GET /api/v1/settings` — Get notification & preference settings
- `PUT|PATCH /api/v1/settings` — Partial (PATCH-style) settings update

## FCEService (`/api/v1/fitness`)
- `POST /api/v1/fitness/weight-goal-activity`
- `POST /api/v1/fitness/calculate`
- `POST /api/v1/fitness/assign-plan`
- `GET /api/v1/fitness/metrics/{userId}`
- `GET /api/v1/fitness/stats/{userId}`
- `PUT /api/v1/fitness/recalculate/{userId}`
- `GET /api/v1/fitness/plan-configs`
- `GET /api/v1/fitness/plans/{planId}`

## WorkoutService (`/api/workouts`, `/api/workout-plans`, `/api/exercises`)
- `GET /api/workouts`
- `GET /api/workouts/{id}`
- `GET /api/workouts/by-plan/{planId}`
- `GET /api/workouts/category/{categoryName}`
- `POST /api/workouts/{id}/start` — Idempotent active session start
- `GET /api/workout-plans`, `GET /api/workout-plans/{planId}`
- `GET /api/exercises`, `GET /api/exercises/{id}`

## ProgressTrackingService (`/api/v1/progress`)
- `POST /api/v1/progress/workouts` — Log workout, update streaks, unlock achievements
- `POST /api/v1/progress/weight` — Record weight (40–200 kg), publish `WeightUpdatedEvent`
- `GET /api/v1/progress` — Current user overview (stats, recent workouts/weights, achievements)
- `GET /api/v1/progress/{userId}` — Overview by user
- `GET /api/v1/progress/weight-history/{userId}`
- `GET /api/v1/progress/achievements`
- `GET /api/v1/progress/stats/{userId}`

## NutritionService (`/api/v1/nutrition`)
- `GET /api/v1/nutrition/recommendations`
- `GET /api/v1/nutrition/recommendations/{userId}`
- `GET /api/v1/nutrition/meals/{id}`
- `GET /api/v1/nutrition/meal-plans`
- `GET /api/v1/nutrition/meal-plans/by-calories`

## SubscriptionService (`/api/v1/subscription`)
- `GET /api/v1/subscription/status/{userId}`
- `POST /api/v1/subscription/upgrade` — Upgrade to Premium (idempotent, emits `SubscriptionUpgradedEvent`)
- `POST /api/v1/subscription/cancel` — Cancel to Free (emits `SubscriptionCancelledEvent`)

## NotificationService (`/api/v1/notifications`)
- `GET /api/v1/notifications?unreadOnly=false&page=1&pageSize=20`
- `PUT /api/v1/notifications/{id}/read` — Ownership-enforced mark read

## SmartCoachService
- **Deferred / Planned (v2)** — No active routes.
