# Architecture Decision Records

## ADR-01: PostgreSQL full-text search instead of Elasticsearch

**Context.** The job list needs fast text search with relevance ranking and filters. The original design considered a dedicated Elasticsearch cluster.

**Decision.** Use PostgreSQL's built-in FTS: a generated `tsvector` column over title, company, location and description, indexed with GIN, queried with `plainto_tsquery` and ranked with `ts_rank`.

**Rationale.** Every hosting option available to this project on a free tier offers PostgreSQL but none offers a managed Elasticsearch cluster. At the data volumes a job board of this size serves, PostgreSQL FTS covers the requirement with zero extra infrastructure to run, secure and synchronize.

**Trade-off.** Elasticsearch would add faceting, typo tolerance and horizontal scale beyond what a single PostgreSQL node provides. If search volume ever justifies it, the search code sits behind one query path in `Program.cs` and can be swapped without touching the API contract.

## ADR-02: Free-tier deployment behind the same container boundary as the AWS reference design

**Context.** The reference architecture targets AWS (ECS Fargate, RDS, S3, CloudFront). Deploying it as-is requires a payment method on file with AWS, which is not available to the project owner from Syria.

**Decision.** Deploy on free-tier equivalents: Render (Docker host) for ECS, Neon (serverless PostgreSQL) for RDS, Render Key Value for ElastiCache/Redis, Vercel for the frontend + CDN. The application is packaged as a single Docker image and reads all service locations from environment variables, so the AWS deployment remains a configuration change, not a code change.

**Trade-off.** Free tiers add cold starts (Render spins down on idle) and lower resource ceilings than the AWS target. Accepted for a portfolio deployment; the honest mapping is documented instead of claiming AWS infrastructure that is not provisioned.

## ADR-03: Everything runs in Docker

**Context.** Development, CI and production should run the same artifact.

**Decision.** One multi-stage `api/Dockerfile` (SDK build → ASP.NET runtime), `docker-compose.yml` for local orchestration with PostgreSQL and Redis, and a CI job that builds the image on every push.

**Trade-off.** A slightly longer CI run; offset by never debugging environment drift.

## ADR-04: Optional Redis with a no-op fallback

**Context.** Local development and CI should not require a Redis server.

**Decision.** `CacheService` checks for `REDIS_URL` at startup; without it, cache reads miss and writes no-op. The 5-minute job-list cache activates automatically once `REDIS_URL` is set, with `jobs:*` invalidation on every write path.

**Trade-off.** Behavior differs between dev and production cache layers; mitigated by exercising the invalidation logic in tests against the same code path.

## ADR-05: Render Key Value instead of Upstash for Redis

**Context.** ADR-02 originally selected Upstash as the free-tier Redis. Provisioning it requires an interactive browser session, and the shared browser route that holds the Upstash sign-in was occupied while the alternative routes are frequently blocked on that site.

**Decision.** Use Render Key Value, Render's Redis-compatible free tier (25 MB), for the job-list cache.

**Rationale.** Same Redis protocol, so `CacheService` works unchanged with only a different `REDIS_URL`. It is free, permanent (no expiry), needs no payment method, and lives in the same Render workspace as the API, which removes an external dependency from the deployment.

**Trade-off.** The free Key Value tier has no persistence and a 25 MB ceiling; both are acceptable for an ephemeral response cache. Upstash remains a drop-in replacement via `REDIS_URL` if persistence or capacity is ever needed.
