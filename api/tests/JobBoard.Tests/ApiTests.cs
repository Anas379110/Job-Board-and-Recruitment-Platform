using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JobBoard.Tests;

public class ApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiTests(WebApplicationFactory<Program> factory)
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", "test-secret-key-with-32+characters!!");
        _client = factory.CreateClient();
    }

    private async Task<string> Register(string email, string role)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/register",
            new { email, password = "Password123!", name = "Test User", role });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<AuthBody>();
        return body!.Token;
    }

    private record AuthBody(string Token, Guid Id, string Name, string Role);

    private async Task<Guid> PostJob(string token, string title = "Backend Engineer")
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/jobs");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(new
        {
            title, company = "OneTech", location = "Remote", type = "Remote",
            description = "Build and maintain distributed backend services at scale.",
            requirements = "C#, PostgreSQL, Docker", salaryMin = 2000, salaryMax = 4000, currency = "USD"
        });
        var resp = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var job = await resp.Content.ReadFromJsonAsync<JobBody>();
        return job!.Id;
    }

    private record JobBody(Guid Id);

    [Fact]
    public async Task Root_returns_landing_and_health_is_ok()
    {
        var root = await _client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, root.StatusCode);
        Assert.Contains("text/html", root.Content.Headers.ContentType!.ToString());
        var health = await _client.GetFromJsonAsync<HealthBody>("/health");
        Assert.True(health!.Database);
    }
    private record HealthBody(string Status, bool Database, DateTime Time);

    [Fact]
    public async Task Register_login_and_duplicate_email_conflict()
    {
        var email = $"dup-{Guid.NewGuid()}@test.dev";
        await Register(email, "Employer");
        var dup = await _client.PostAsJsonAsync("/api/auth/register",
            new { email, password = "Password123!", name = "Again", role = "Employer" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "Password123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var bad = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
    }

    [Fact]
    public async Task Candidate_cannot_post_job_employer_can()
    {
        var candToken = await Register($"cand-{Guid.NewGuid()}@test.dev", "Candidate");
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/jobs");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", candToken);
        req.Content = JsonContent.Create(new { title = "Nope job", company = "X", location = "Y", type = "FullTime", description = "A candidate should never create this job." });
        var forbidden = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var empToken = await Register($"emp-{Guid.NewGuid()}@test.dev", "Employer");
        var jobId = await PostJob(empToken);
        Assert.NotEqual(Guid.Empty, jobId);
    }

    [Fact]
    public async Task Search_filters_by_query_and_location()
    {
        var empToken = await Register($"emp-{Guid.NewGuid()}@test.dev", "Employer");
        await PostJob(empToken, "Unique Flutter Artisan");
        var list = await _client.GetFromJsonAsync<ListBody>("/api/jobs?q=Flutter");
        Assert.Contains(list!.Jobs, j => j.Title.Contains("Flutter"));
        var none = await _client.GetFromJsonAsync<ListBody>("/api/jobs?q=nomatch-xyz-123");
        Assert.Empty(none!.Jobs);
    }
    private record ListBody(int Total, int Page, int PageSize, List<JobItem> Jobs);
    private record JobItem(Guid Id, string Title);

    [Fact]
    public async Task Apply_once_and_duplicate_conflict_and_owner_sees_applicant()
    {
        var empToken = await Register($"emp-{Guid.NewGuid()}@test.dev", "Employer");
        var jobId = await PostJob(empToken, "Apply Target Role");
        var candToken = await Register($"cand-{Guid.NewGuid()}@test.dev", "Candidate");

        var apply = Post(candToken, $"/api/jobs/{jobId}/apply", new { coverLetter = "I am a strong fit for this role." });
        Assert.Equal(HttpStatusCode.Created, (await apply).StatusCode);
        var again = await Post(candToken, $"/api/jobs/{jobId}/apply", new { coverLetter = "Trying a second application." });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var mine = await GetWithAuth<List<AppBody>>(candToken, "/api/my/applications");
        Assert.Single(mine!);

        var applicants = await GetWithAuth<List<AppBody>>(empToken, $"/api/employer/jobs/{jobId}/applications");
        Assert.Single(applicants!);

        var status = await Post(empToken, $"/api/employer/applications/{applicants![0].Id}/status", new { status = "Interview" });
        Assert.Equal(HttpStatusCode.NoContent, status.StatusCode);
        var updated = await GetWithAuth<List<AppBody>>(candToken, "/api/my/applications");
        Assert.Equal("Interview", updated![0].Status);
    }
    private record AppBody(Guid Id, string Status);

    [Fact]
    public async Task Non_owner_cannot_close_job_and_unauthenticated_is_rejected()
    {
        var owner = await Register($"emp-{Guid.NewGuid()}@test.dev", "Employer");
        var other = await Register($"emp-{Guid.NewGuid()}@test.dev", "Employer");
        var jobId = await PostJob(owner, "Close Guard Role");

        var anon = await _client.PostAsync($"/api/jobs/{jobId}/close", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anon.StatusCode);

        var notOwner = await Post(other, $"/api/jobs/{jobId}/close", null);
        Assert.Equal(HttpStatusCode.Forbidden, notOwner.StatusCode);

        var ok = await Post(owner, $"/api/jobs/{jobId}/close", null);
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        var gone = await _client.GetAsync($"/api/jobs/{jobId}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    private async Task<HttpResponseMessage> Post(string token, string url, object? body)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) req.Content = JsonContent.Create(body);
        return await _client.SendAsync(req);
    }

    private async Task<T?> GetWithAuth<T>(string token, string url)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var resp = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return await resp.Content.ReadFromJsonAsync<T>();
    }
}
