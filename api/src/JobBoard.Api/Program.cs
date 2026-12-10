using System.Security.Claims;
using System.Text;
using JobBoard.Api;
using JobBoard.Api.Data;
using JobBoard.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

builder.Services.AddDbContext<AppDb>(opt =>
{
    var conn = builder.Configuration["DATABASE_URL"] ?? builder.Configuration.GetConnectionString("Default");
    if (!string.IsNullOrWhiteSpace(conn))
    {
        // Accept both Npgsql-style ("Host=...") and URI-style ("postgresql://user:pass@host/db", Neon format)
        if (conn.StartsWith("postgres", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(conn);
            var userInfo = uri.UserInfo.Split(':', 2);
            conn = $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};Database={uri.AbsolutePath.Trim('/')};Username={userInfo[0]};Password={userInfo[1]};SSL Mode=Require;Trust Server Certificate=true";
        }
        opt.UseNpgsql(conn);
    }
    else
    {
        opt.UseInMemoryDatabase("jobboard");
    }
});
builder.Services.AddSingleton<JwtService>();
builder.Services.AddSingleton<CacheService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    var secret = builder.Configuration["JWT_SECRET"] ?? "dev-only-secret-change-me";
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false, ValidateAudience = false, ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret.PadRight(32, '.'))),
    };
});
builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    var origins = builder.Configuration["FRONTEND_ORIGIN"] ?? "*";
    if (origins == "*") p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    else p.WithOrigins(origins.Split(',', StringSplitOptions.TrimEntries)).AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    if (db.Database.IsNpgsql())
    {
        if (app.Configuration["APPLY_MIGRATIONS"] == "true") db.Database.Migrate();
        else db.Database.EnsureCreated();
    }
    else db.Database.EnsureCreated();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Text(LandingHtml(), "text/html"));
app.MapGet("/api", () => Results.Json(new
{
    name = "Job Board & Recruitment Platform API",
    docs = "/api",
    endpoints = new[]
    {
        "GET /health", "POST /api/auth/register", "POST /api/auth/login",
        "GET /api/jobs?q=&location=&type=&page=", "GET /api/jobs/{id}",
        "POST /api/jobs (employer)", "PUT /api/jobs/{id} (owner)", "POST /api/jobs/{id}/close (owner)",
        "POST /api/jobs/{id}/apply (candidate)", "GET /api/my/applications (candidate)",
        "GET /api/employer/jobs (employer)", "GET /api/employer/jobs/{id}/applications (owner)",
        "POST /api/employer/applications/{id}/status (owner)"
    }
}));
app.MapGet("/health", async (AppDb db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return Results.Json(new { status = canConnect ? "ok" : "degraded", database = canConnect, time = DateTime.UtcNow });
});

var auth = app.MapGroup("/api/auth");
auth.MapPost("/register", async (RegisterRequest req, AppDb db, JwtService jwt) =>
{
    if (await db.Users.AnyAsync(u => u.Email == req.Email)) return Results.Conflict(new { error = "email already registered" });
    var user = new User { Email = req.Email, Name = req.Name, Role = req.Role, PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password) };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Ok(new AuthResponse(jwt.Issue(user), user.Id, user.Name, user.Role.ToString()));
});
auth.MapPost("/login", async (LoginRequest req, AppDb db, JwtService jwt) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
    if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash)) return Results.Unauthorized();
    return Results.Ok(new AuthResponse(jwt.Issue(user), user.Id, user.Name, user.Role.ToString()));
});

static JobDto ToDto(Job j) => new(j.Id, j.Title, j.Company, j.Location, j.Type.ToString(),
    j.Description, j.Requirements, j.SalaryMin, j.SalaryMax, j.Currency, j.CreatedAt, j.Applications.Count);

app.MapGet("/api/jobs", async (AppDb db, CacheService cache, string? q, string? location, JobType? type, int page = 1, int pageSize = 20) =>
{
    page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
    var cacheKey = $"jobs:{q}:{location}:{type}:{page}:{pageSize}";
    var cached = await cache.GetAsync<JobListResponse>(cacheKey);
    if (cached is not null) return Results.Json(cached);

    var query = db.Jobs.Where(j => j.IsActive).Include(j => j.Applications).AsQueryable();
    if (!string.IsNullOrWhiteSpace(q))
    {
        query = db.Database.IsNpgsql()
            ? query.Where(j => j.SearchVector!.Matches(EF.Functions.WebSearchToTsQuery("english", q)))
            : query.Where(j => j.Title.Contains(q) || j.Description.Contains(q) || j.Company.Contains(q));
    }
    if (!string.IsNullOrWhiteSpace(location))
        query = query.Where(j => j.Location.ToLower().Contains(location.ToLower()));
    if (type is not null) query = query.Where(j => j.Type == type);

    var total = await query.CountAsync();
    var jobs = await query.OrderByDescending(j => j.CreatedAt)
        .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    var resp = new JobListResponse(total, page, pageSize, jobs.Select(ToDto).ToList());
    await cache.SetAsync(cacheKey, resp, TimeSpan.FromMinutes(5));
    return Results.Json(resp);
});

app.MapGet("/api/jobs/{id:guid}", async (Guid id, AppDb db) =>
{
    var job = await db.Jobs.Include(j => j.Applications).FirstOrDefaultAsync(j => j.Id == id && j.IsActive);
    return job is null ? Results.NotFound() : Results.Json(ToDto(job));
});

app.MapPost("/api/jobs", async (JobRequest req, ClaimsPrincipal user, AppDb db, CacheService cache) =>
{
    if (user.FindFirstValue(ClaimTypes.Role) != "Employer") return Results.Forbid();
    var job = new Job
    {
        EmployerId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub")!),
        Title = req.Title, Company = req.Company, Location = req.Location, Type = req.Type,
        Description = req.Description, Requirements = req.Requirements ?? "",
        SalaryMin = req.SalaryMin, SalaryMax = req.SalaryMax, Currency = req.Currency ?? "USD",
    };
    if (job.SalaryMin > job.SalaryMax && job.SalaryMax is not null) return Results.BadRequest(new { error = "salaryMin exceeds salaryMax" });
    db.Jobs.Add(job);
    await db.SaveChangesAsync();
    await cache.InvalidateJobsAsync();
    return Results.Created($"/api/jobs/{job.Id}", ToDto(job));
}).RequireAuthorization();

app.MapPut("/api/jobs/{id:guid}", async (Guid id, JobRequest req, ClaimsPrincipal user, AppDb db, CacheService cache) =>
{
    var job = await db.Jobs.FindAsync(id);
    if (job is null) return Results.NotFound();
    if (job.EmployerId.ToString() != (user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier))) return Results.Forbid();
    job.Title = req.Title; job.Company = req.Company; job.Location = req.Location; job.Type = req.Type;
    job.Description = req.Description; job.Requirements = req.Requirements ?? "";
    job.SalaryMin = req.SalaryMin; job.SalaryMax = req.SalaryMax; job.Currency = req.Currency ?? "USD";
    await db.SaveChangesAsync();
    await cache.InvalidateJobsAsync();
    return Results.Json(ToDto(job));
}).RequireAuthorization();

app.MapPost("/api/jobs/{id:guid}/close", async (Guid id, ClaimsPrincipal user, AppDb db, CacheService cache) =>
{
    var job = await db.Jobs.FindAsync(id);
    if (job is null) return Results.NotFound();
    if (job.EmployerId.ToString() != (user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier))) return Results.Forbid();
    job.IsActive = false;
    await db.SaveChangesAsync();
    await cache.InvalidateJobsAsync();
    return Results.NoContent();
}).RequireAuthorization();

app.MapPost("/api/jobs/{id:guid}/apply", async (Guid id, ApplyRequest req, ClaimsPrincipal user, AppDb db) =>
{
    if (user.FindFirstValue(ClaimTypes.Role) != "Candidate") return Results.Forbid();
    var candidateId = Guid.Parse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var job = await db.Jobs.FindAsync(id);
    if (job is null || !job.IsActive) return Results.NotFound();
    var exists = await db.Applications.AnyAsync(a => a.JobId == id && a.CandidateId == candidateId);
    if (exists) return Results.Conflict(new { error = "already applied" });
    db.Applications.Add(new Application { JobId = id, CandidateId = candidateId, CoverLetter = req.CoverLetter });
    await db.SaveChangesAsync();
    return Results.Created($"/api/my/applications", new { applied = true });
}).RequireAuthorization();

app.MapGet("/api/my/applications", async (ClaimsPrincipal user, AppDb db) =>
{
    var candidateId = Guid.Parse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var apps = await db.Applications.Where(a => a.CandidateId == candidateId)
        .Include(a => a.Job).Include(a => a.Candidate)
        .OrderByDescending(a => a.CreatedAt).ToListAsync();
    return Results.Json(apps.Select(a => new ApplicationDto(a.Id, a.JobId, a.Job!.Title, a.Job.Company, a.Candidate!.Name, a.CoverLetter, a.Status.ToString(), a.CreatedAt)));
}).RequireAuthorization();

app.MapGet("/api/employer/jobs", async (ClaimsPrincipal user, AppDb db) =>
{
    if (user.FindFirstValue(ClaimTypes.Role) != "Employer") return Results.Forbid();
    var employerId = Guid.Parse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var jobs = await db.Jobs.Where(j => j.EmployerId == employerId).Include(j => j.Applications)
        .OrderByDescending(j => j.CreatedAt).ToListAsync();
    return Results.Json(jobs.Select(ToDto));
}).RequireAuthorization();

app.MapGet("/api/employer/jobs/{id:guid}/applications", async (Guid id, ClaimsPrincipal user, AppDb db) =>
{
    var job = await db.Jobs.FindAsync(id);
    if (job is null) return Results.NotFound();
    if (job.EmployerId.ToString() != (user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier))) return Results.Forbid();
    var apps = await db.Applications.Where(a => a.JobId == id).Include(a => a.Job).Include(a => a.Candidate)
        .OrderByDescending(a => a.CreatedAt).ToListAsync();
    return Results.Json(apps.Select(a => new ApplicationDto(a.Id, a.JobId, a.Job!.Title, a.Job.Company, a.Candidate!.Name, a.CoverLetter, a.Status.ToString(), a.CreatedAt)));
}).RequireAuthorization();

app.MapPost("/api/employer/applications/{id:guid}/status", async (Guid id, StatusRequest req, ClaimsPrincipal user, AppDb db) =>
{
    var appRow = await db.Applications.Include(a => a.Job).FirstOrDefaultAsync(a => a.Id == id);
    if (appRow is null) return Results.NotFound();
    if (appRow.Job!.EmployerId.ToString() != (user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier))) return Results.Forbid();
    appRow.Status = req.Status;
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

app.Run();

string LandingHtml() => """
<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Job Board &amp; Recruitment Platform API</title>
<style>body{font-family:system-ui,sans-serif;background:#0b3d33;color:#f5efe3;margin:0;display:grid;place-items:center;min-height:100vh}
main{max-width:640px;padding:2rem}h1{font-size:1.6rem}code{background:#08281f;padding:.15rem .45rem;border-radius:.4rem}
a{color:#e2b45a}ul{line-height:2}.pill{display:inline-block;background:#c98a2d;color:#08281f;font-weight:700;border-radius:999px;padding:.2rem .8rem;font-size:.8rem}</style></head>
<body><main><span class="pill">API online</span>
<h1>Job Board &amp; Recruitment Platform API</h1>
<p>Employer and candidate portals, PostgreSQL full-text search, Redis caching. JSON endpoint index at <a href="/api">/api</a>, health at <a href="/health">/health</a>.</p>
<ul><li><code>GET /api/jobs?q=&amp;location=&amp;type=</code> public search</li>
<li><code>POST /api/auth/register</code> / <code>/login</code> JWT auth</li>
<li><code>POST /api/jobs/{id}/apply</code> candidate applications</li>
<li><code>GET /api/employer/jobs</code> employer dashboard</li></ul>
</main></body></html>
""";

public partial class Program { }
