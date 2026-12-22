# Database Schemas & ERDs (Database-per-Service)

Each active microservice owns an isolated SQL Server 2022 database. Services using MassTransit EF Core Outbox also include `InboxState`, `OutboxMessage`, `OutboxState`, and `ProcessedMessages` (`PK: (EventId, ConsumerName)`).

## Global Ownership Map

```mermaid
flowchart TB
    Auth[(AuthenticationDb)] -->|long UserId| UserProfile[(UserProfileDb)]
    Auth -->|long UserId| Progress[(ProgressTrackingDb)]
    Auth -->|long UserId| Sub[(SubscriptionDb)]
    Auth -->|long UserId| Notify[(NotificationDb)]
    Auth -.->|legacy int UserId*| FCE[(FCEDb)]
    Auth -.->|legacy int UserId*| Nutrition[(NutritionDb)]
    Auth -.->|legacy Guid UserId*| Workout[(WorkoutDb)]
```

---

## UserProfileDb

```mermaid
erDiagram
    UserProfiles ||--|| UserSettings : has
    UserProfiles {
        bigint UserId PK
        nvarchar Email
        nvarchar DisplayName
        nvarchar Bio
        nvarchar Gender
        date DateOfBirth
        float HeightCm
        float WeightKg
        nvarchar AvatarUrl
        bit IsPremiumCached
        nvarchar SubscriptionTierCached
        bit IsProfileCompleted
        datetime2 CreatedAtUtc
        datetime2 UpdatedAtUtc
    }
    UserSettings {
        bigint UserId PK,FK
        nvarchar PreferredUnitSystem
        nvarchar Language
        bit PushNotificationsEnabled
        bit EmailNotificationsEnabled
        bit WorkoutRemindersEnabled
        bit DarkModeEnabled
        datetime2 UpdatedAtUtc
    }
```

## ProgressTrackingDb

```mermaid
erDiagram
    UserProgressStats ||--o{ WorkoutLogs : tracks
    UserProgressStats ||--o{ WeightEntries : tracks
    UserProgressStats ||--o{ UserAchievements : earns
    UserProgressStats {
        bigint UserId PK
        int TotalWorkoutsCompleted
        int TotalMinutesTrained
        int TotalCaloriesBurned
        int CurrentStreakDays
        int LongestStreakDays
        date LastWorkoutDateUtc
        float LatestWeightKg
        datetime2 UpdatedAtUtc
    }
    WorkoutLogs {
        uniqueidentifier Id PK
        bigint UserId
        uniqueidentifier WorkoutId
        uniqueidentifier SessionId
        int DurationMinutes
        int CaloriesBurned
        datetime2 CompletedAtUtc
    }
    WeightEntries {
        uniqueidentifier Id PK
        bigint UserId
        float WeightKg
        nvarchar Notes
        datetime2 RecordedAtUtc
    }
    UserAchievements {
        uniqueidentifier Id PK
        bigint UserId
        nvarchar AchievementCode UK
        nvarchar Title
        nvarchar Description
        datetime2 EarnedAtUtc
    }
```

## SubscriptionDb

```mermaid
erDiagram
    Subscriptions ||--o{ SubscriptionHistories : logs
    Subscriptions {
        bigint UserId PK
        nvarchar Tier
        nvarchar Status
        datetime2 StartedAtUtc
        datetime2 ExpiresAtUtc
        datetime2 CancelledAtUtc
        datetime2 UpdatedAtUtc
    }
    SubscriptionHistories {
        uniqueidentifier Id PK
        bigint UserId
        nvarchar FromTier
        nvarchar ToTier
        nvarchar Action
        nvarchar Reason
        datetime2 OccurredAtUtc
    }
```

## NotificationDb

```mermaid
erDiagram
    Notifications {
        uniqueidentifier Id PK
        bigint UserId
        nvarchar Type
        nvarchar Title
        nvarchar Message
        nvarchar ReferenceCode
        bit IsRead
        datetime2 CreatedAtUtc
        datetime2 ReadAtUtc
    }
```

## Shared Messaging Tables (Outbox & Idempotency)

```mermaid
erDiagram
    ProcessedMessages {
        uniqueidentifier EventId PK
        nvarchar ConsumerName PK
        datetime2 ProcessedAtUtc
    }
    OutboxMessage {
        bigint SequenceNumber PK
        uniqueidentifier MessageId
        nvarchar Body
        datetime2 SentTime
    }
```
