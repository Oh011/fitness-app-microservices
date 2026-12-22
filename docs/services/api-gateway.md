# ApiGateway

- **Status:** Active
- **Port:** `5000 → 8080`
- **Responsibilities:** YARP reverse proxy for all 8 active services, JWT validation (`AUTH_TOKEN_INVALID`), atomic Lua Redis sliding-window rate limiting (`Anonymous: 50/hr`, `Free: 500/hr`, `Premium: 2000/hr`), in-memory fallback during Redis outages, trusted header minting (`X-User-Id`, `X-User-Role`, `X-Subscription-Tier`), correlation ID assignment, and aggregated `/health/services`.
- **Events Consumed:** `SubscriptionUpgradedEvent`, `SubscriptionCancelledEvent` (immediately updates `sub:tier:{userId}` in Redis).
- **Tests:** `tests/ApiGateway.Tests` (7 passing tests).
