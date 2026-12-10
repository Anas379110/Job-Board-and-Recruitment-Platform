# Tech Stack

## Backend
- ASP.NET Core 8 (minimal APIs), C# 12
- Entity Framework Core 8 with Npgsql (PostgreSQL) and InMemory provider for tests
- PostgreSQL full-text search: generated `tsvector` column + GIN index
- JWT bearer authentication (HMAC-SHA256), BCrypt.Net-Next password hashing
- StackExchange.Redis with no-op fallback

## Frontend (in progress)
- Next.js 15, React, TypeScript, TanStack Query
- next-intl (Arabic / English)
- JobPosting JSON-LD structured data

## Infrastructure
- Docker (multi-stage build) + docker-compose for local development
- GitHub Actions CI: restore, build, test, Docker image build
- Deployment: Render (API) · Neon (PostgreSQL) · Render Key Value (Redis) · Vercel (frontend)
- Reference architecture: AWS ECS Fargate + RDS + S3 + CloudFront (see ADR-02)

## Testing
- xUnit + Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory against the in-memory provider)
