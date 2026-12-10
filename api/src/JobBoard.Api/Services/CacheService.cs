using System.Text.Json;
using StackExchange.Redis;

namespace JobBoard.Api.Services;

// Redis cache with a no-op fallback so the API runs (slower) when Redis is not configured.
public class CacheService(IConfiguration config, ILogger<CacheService> logger) : IDisposable
{
    private readonly Lazy<ConnectionMultiplexer?> _conn = new(() =>
    {
        var url = config["REDIS_URL"];
        if (string.IsNullOrWhiteSpace(url)) return null;
        try { return ConnectionMultiplexer.Connect(url); }
        catch (Exception ex) { logger.LogWarning("Redis unavailable: {Msg}", ex.Message); return null; }
    });

    public async Task<T?> GetAsync<T>(string key)
    {
        var db = _conn.Value?.GetDatabase();
        if (db is null) return default;
        var raw = await db.StringGetAsync(key);
        return raw.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>(raw!);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl)
    {
        var db = _conn.Value?.GetDatabase();
        if (db is null) return;
        await db.StringSetAsync(key, JsonSerializer.Serialize(value), ttl);
    }

    public async Task InvalidateJobsAsync()
    {
        var db = _conn.Value?.GetDatabase();
        if (db is null) return;
        var endpoints = _conn.Value!.GetEndPoints();
        foreach (var ep in endpoints)
        {
            var server = _conn.Value.GetServer(ep);
            await foreach (var key in server.KeysAsync(pattern: "jobs:*"))
                await db.KeyDeleteAsync(key);
        }
    }

    public void Dispose() => _conn.Value?.Dispose();
}
