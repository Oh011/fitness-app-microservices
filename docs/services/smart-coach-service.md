# SmartCoachService — Deferred / Planned (v2)

- **Status:** **Deferred / Planned (v2)**
- **Excluded From:** Active `ApiGateway` YARP routing, RabbitMQ/MassTransit consumers, and v1 health aggregation.
- **Planned Scope (v2):**
  - `POST /api/v1/smart-coach/chat` (AI coaching assistant; Free tier capped at 5 messages / 24h)
  - `GET /api/v1/smart-coach/history`
  - `GET /api/v1/home` (cache-first dashboard feed with 30-min Redis TTL)
- **Reserved Infrastructure:** `SmartCoachDb` placeholder remains in `docker-compose.yml`.
