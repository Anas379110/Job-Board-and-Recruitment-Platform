# Architecture

## Deployed components

- **Web API (ASP.NET Core 8):** single Docker image serving the REST API, a landing page at `/` and a JSON index at `/api`. Minimal APIs organized by resource, role-based authorization enforced per endpoint.
- **PostgreSQL (Neon, serverless):** users, jobs, applications. A generated `tsvector` column with a GIN index powers full-text search; composite unique constraint `(JobId, CandidateId)` prevents duplicate applications.
- **Redis (Render Key Value):** 5-minute cache over the public job list, invalidated on any job write.
- **Frontend (Vercel, in progress):** Next.js SSR with `JobPosting` structured data.

## Request flow

Client → API → JWT validation + role check → business logic → PostgreSQL (or Redis cache for job lists) → JSON response.

## AWS reference architecture

The design target is AWS: the same Docker image on ECS Fargate behind an Application Load Balancer, RDS PostgreSQL, ElastiCache Redis, and the frontend on S3 + CloudFront. Because every service location is injected through environment variables (`DATABASE_URL`, `REDIS_URL`, `JWT_SECRET`, `FRONTEND_ORIGIN`), moving from the free-tier deployment to AWS is a provisioning exercise with no code changes. The current deployment and the reasons for the substitution are in `docs/DECISIONS.md` (ADR-02).

## Scaling notes

The API is stateless (JWT, externalized cache and database), so it scales horizontally behind a load balancer without session affinity. The GIN-indexed search column keeps full-text queries off sequential scans as the job table grows.
