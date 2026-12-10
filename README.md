# Job Board & Recruitment Platform

End-to-end job listing platform with employer and candidate portals.

**Stack:** ASP.NET Core 8 · EF Core · PostgreSQL full-text search · Redis cache · JWT auth · Next.js (frontend) · Docker

**Live:** [Web app](https://job-board-and-recruitment-platform-five.vercel.app) · [API](https://jobboard-api-cvqx.onrender.com)

## What it does

- Public job board with full-text search, location/type filters and pagination
- Employer portal: post, edit and close jobs; review applicants; move applications through statuses (Applied → Reviewed → Interview → Offer/Rejected)
- Candidate portal: register, apply with a cover letter, track application status
- JWT authentication with role-based authorization (Employer / Candidate), BCrypt password hashing
- Redis-backed response cache for the job list with automatic invalidation on writes
- PostgreSQL full-text search via a generated `tsvector` column with a GIN index

## Repository layout

```
api/                 ASP.NET Core 8 Web API (solution, Dockerfile, compose)
  src/JobBoard.Api/  application source
  tests/             xUnit integration tests (WebApplicationFactory)
web/                 Next.js frontend (in progress)
.github/workflows/   CI: build, test, Docker image build
docs/                architecture and decision records
```

## Run it

Local dev without any external services (falls back to in-memory database, cache disabled):

```bash
cd api/src/JobBoard.Api
dotnet run
# open http://localhost:5xxx  → landing page, API index at /api
```

Full stack with Docker (API + PostgreSQL + Redis):

```bash
cd api
docker compose up --build
```

Tests:

```bash
cd api
dotnet test
```

## Configuration

| Variable          | Purpose                                                        |
| ----------------- | -------------------------------------------------------------- |
| `DATABASE_URL`    | PostgreSQL connection, Npgsql or URI format (Neon-compatible)  |
| `REDIS_URL`       | Redis endpoint; without it the cache layer no-ops              |
| `JWT_SECRET`      | signing key for auth tokens (32+ characters)                   |
| `FRONTEND_ORIGIN` | allowed CORS origin for the web app                            |

## Deployment

The reference architecture targets AWS (ECS Fargate + RDS + S3 + CloudFront) and is documented in `docs/ARCHITECTURE.md`. The live deployment uses free-tier equivalents behind the same container boundary: Render (Docker API), Neon (serverless PostgreSQL), Render Key Value (Redis) and Vercel (frontend). The substitution and its reasoning are recorded in `docs/DECISIONS.md`.

## API surface

| Method | Endpoint                              | Access    |
| ------ | ------------------------------------- | --------- |
| GET    | `/` `/api` `/health`                  | public    |
| POST   | `/api/auth/register` `/api/auth/login`| public    |
| GET    | `/api/jobs` (q, location, type, page) | public    |
| GET    | `/api/jobs/{id}`                      | public    |
| POST/PUT/DELETE | `/api/jobs[/{id}]`           | employer (owner) |
| POST   | `/api/jobs/{id}/close`                | employer (owner) |
| POST   | `/api/jobs/{id}/apply`                | candidate |
| GET    | `/api/my/applications`                | candidate |
| GET    | `/api/employer/jobs`                  | employer  |
| GET    | `/api/employer/jobs/{id}/applications`| employer (owner) |
| POST   | `/api/employer/applications/{id}/status` | employer (owner) |

---

منصة توظيف متكاملة ببوابتين للشركات والباحثين عن عمل: نشر الوظائف وإدارتها، بحث نصي كامل في PostgreSQL، تتبع حالات التقديم، ومصادقة JWT مع صلاحيات حسب الدور. التفاصيل التقنية في `docs/`.
