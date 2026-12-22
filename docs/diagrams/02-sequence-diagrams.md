# End-to-End Sequence Diagrams

## 1. User Onboarding Flow

```mermaid
sequenceDiagram
    actor U as User
    participant GW as ApiGateway
    participant Auth as AuthenticationService
    participant MQ as RabbitMQ (Outbox)
    participant Profile as UserProfileService
    participant Sub as SubscriptionService

    U->>GW: POST /api/v1/auth/register
    GW->>Auth: Forward + X-Correlation-Id
    Auth->>Auth: Create ApplicationUser (long Id)
    Auth-->>MQ: UserRegisteredEvent (via Outbox)
    Auth-->>U: 201 Created

    MQ-->>Profile: UserRegisteredEvent
    Profile->>Profile: Dedupe ProcessedMessages & create Profile + Settings
    MQ-->>Sub: UserRegisteredEvent
    Sub->>Sub: Dedupe ProcessedMessages & create Free subscription

    U->>GW: PUT /api/v1/profile
    GW->>Profile: Forward + X-User-Id
    Profile->>Profile: Mark IsProfileCompleted = true
    Profile-->>MQ: ProfileCompletedEvent (first completion only)
    Profile-->>U: 200 OK
```

## 2. Login & Brute-Force Lockout Flow

```mermaid
sequenceDiagram
    actor U as User
    participant GW as ApiGateway
    participant Auth as AuthenticationService
    participant Redis as Redis

    U->>GW: POST /api/v1/auth/login
    GW->>Redis: Check rl:anon:{ip} (50/hr)
    alt Quota Exceeded
        GW-->>U: 429 RATE_LIMIT_EXCEEDED + Retry-After
    else Allowed
        GW->>Auth: Forward login request
        Auth->>Auth: Verify password hash
        alt 5th failed attempt in 15 min
            Auth->>Auth: Set IsLocked = true, LockoutEnd = +15m
            Auth-->>U: 423/401 AUTH_ACCOUNT_LOCKED
        else Valid credentials
            Auth->>Auth: Reset RetryCount, issue JWT + rotating RefreshToken
            Auth-->>U: 200 OK (access + refresh tokens)
        end
    end
```

## 3. Workout → Progress → Achievement → Notification

```mermaid
sequenceDiagram
    actor U as User
    participant GW as ApiGateway
    participant W as WorkoutService
    participant P as ProgressTrackingService
    participant MQ as RabbitMQ (Outbox)
    participant N as NotificationService

    U->>GW: POST /api/workouts/{id}/start
    GW->>W: Forward
    W->>W: Return existing InProgress session or create new (idempotent)
    W-->>U: 200 OK (sessionId)

    U->>GW: POST /api/v1/progress/workouts
    GW->>P: Forward
    P->>P: Persist WorkoutLog, update UTC streak & totals
    P->>P: Evaluate achievements (e.g., STREAK_3)
    P-->>MQ: AchievementEarnedEvent (transactional outbox)
    P-->>U: 201 Created (newly unlocked badges)

    MQ-->>N: AchievementEarnedEvent
    N->>N: Check ProcessedMessages, insert Notification
```

## 4. Weight Update → FCE Recalculation Flow

```mermaid
sequenceDiagram
    actor U as User
    participant GW as ApiGateway
    participant P as ProgressTrackingService
    participant MQ as RabbitMQ (Outbox)
    participant FCE as FCEService
    participant N as NutritionService

    U->>GW: POST /api/v1/progress/weight (80.5 kg)
    GW->>P: Forward
    P->>P: Validate 40–200 kg, save WeightEntry + LatestWeightKg
    P-->>MQ: WeightUpdatedEvent (previous & new weight)
    P-->>U: 201 Created

    U->>GW: GET /api/v1/nutrition/recommendations
    GW->>N: Forward
    N->>FCE: GET calorie target (Polly retry + circuit breaker + X-Correlation-Id)
    FCE-->>N: TargetCalories
    N-->>U: 200 OK (calorie-matched meals)
```

## 5. Subscription Upgrade → Profile & Gateway Rate-Limit Sync

```mermaid
sequenceDiagram
    actor U as User
    participant GW as ApiGateway
    participant Redis as Redis
    participant Sub as SubscriptionService
    participant MQ as RabbitMQ (Outbox)
    participant Profile as UserProfileService
    participant Notify as NotificationService

    U->>GW: POST /api/v1/subscription/upgrade
    GW->>Sub: Forward
    Sub->>Sub: Free -> Premium + write SubscriptionHistory
    Sub-->>MQ: SubscriptionUpgradedEvent (transactional outbox)
    Sub-->>U: 200 OK (Premium active)

    par Async Fan-out
        MQ-->>GW: SubscriptionUpgradedEvent
        GW->>Redis: SET sub:tier:{userId} = Premium
    and
        MQ-->>Profile: SubscriptionUpgradedEvent
        Profile->>Profile: Set IsPremiumCached = true & invalidate profile cache
    and
        MQ-->>Notify: SubscriptionUpgradedEvent
        Notify->>Notify: Insert "Welcome to Premium!" notification
    end

    U->>GW: Next API call (same old JWT)
    GW->>Redis: Reads sub:tier:{userId} = Premium
    GW-->>U: Immediately granted 2000/hr quota!
```
