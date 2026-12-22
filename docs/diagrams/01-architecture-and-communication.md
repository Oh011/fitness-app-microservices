# Architecture & Communication Topology

```mermaid
flowchart TB
    subgraph Edge["Edge Layer"]
        Client([Mobile / Web Client])
        GW[ApiGateway :5000<br/>YARP + JWT + Sliding Window RL]
        Redis[(Redis :6379)]
    end

    subgraph Services["Active Microservices (8)"]
        Auth[AuthenticationService :5001]
        Profile[UserProfileService :5002]
        FCE[FCEService :5003]
        Workout[WorkoutService :5004]
        Progress[ProgressTrackingService :5005]
        Nutrition[NutritionService :5006]
        Sub[SubscriptionService :5007]
        Notify[NotificationService :5008]
    end

    subgraph Deferred["Deferred / Planned (v2)"]
        Coach[SmartCoachService<br/>Not Routed]
    end

    subgraph Broker["Async Event Bus"]
        MQ((RabbitMQ :5672<br/>MassTransit + EF Outbox))
    end

    Client -->|HTTPS + Bearer JWT| GW
    GW <-->|Lua RL + Tier Cache| Redis
    GW --> Auth
    GW --> Profile
    GW --> FCE
    GW --> Workout
    GW --> Progress
    GW --> Nutrition
    GW --> Sub
    GW --> Notify

    Nutrition -->|Sync HTTP + Polly Retry/CB<br/>X-Correlation-Id| FCE
    Profile <-->|Profile Cache| Redis

    Auth -.->|UserRegisteredEvent| MQ
    Profile -.->|ProfileCompletedEvent| MQ
    Progress -.->|WeightUpdatedEvent<br/>AchievementEarnedEvent| MQ
    Sub -.->|SubscriptionUpgradedEvent<br/>SubscriptionCancelledEvent| MQ

    MQ -.->|UserRegisteredEvent<br/>Subscription*Event| Profile
    MQ -.->|UserRegisteredEvent| Sub
    MQ -.->|AchievementEarnedEvent<br/>Subscription*Event| Notify
    MQ -.->|Subscription*Event| GW
```
