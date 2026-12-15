using System.Net.Http.Json;
using System.Text.Json;
using System.Net;
using Xunit;

namespace Replay.Api.Tests;

public sealed class ScenarioIntegrationTests
{
    private static readonly Uri BaseAddress = new(Environment.GetEnvironmentVariable("REPLAY_API_URL") ?? "http://127.0.0.1:5080");

    [Fact]
    public async Task All_four_scenarios_execute_against_compose_services()
    {
        using var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
        using var client = new HttpClient(handler) { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(10) };
        await WaitFor(async () => await Get<Health>(client, "/health"), x => x.Status == "ok", "API health", TimeSpan.FromSeconds(60));
        var password = Environment.GetEnvironmentVariable("REPLAY_DEMO_PASSWORD") ?? throw new InvalidOperationException("Set REPLAY_DEMO_PASSWORD for integration tests.");
        using (var unauthenticated = new HttpClient { BaseAddress = BaseAddress }) {
            using var denied = await unauthenticated.PostAsJsonAsync("/api/reset", new { });
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        }
        await Post<JsonElement>(client, "/api/session", new { password });
        await Post<JsonElement>(client, "/api/reset", new { });
        await WaitFor(() => Get<RabbitStatus>(client, "/api/rabbit/status"), x => x.Connected, "RabbitMQ connection", TimeSpan.FromSeconds(15));

        // Duplicate financial effects: unsafe retries create two rows; guarded retries create one.
        await Post<JsonElement>(client, "/api/idempotency/mode", new { enabled = false });
        var unsafeKey = $"unsafe-{Guid.NewGuid():N}";
        await Post<Charge>(client, "/api/idempotency/charge", new { key = unsafeKey, amountCents = 1250 });
        await Post<Charge>(client, "/api/idempotency/charge", new { key = unsafeKey, amountCents = 1250 });
        var ledger = await Get<Ledger>(client, "/api/idempotency/ledger");
        var unprotectedCount = ledger.Count;
        Assert.Equal(2, unprotectedCount);

        await Post<JsonElement>(client, "/api/idempotency/mode", new { enabled = true });
        var safeKey = $"safe-{Guid.NewGuid():N}";
        await Post<Charge>(client, "/api/idempotency/charge", new { key = safeKey, amountCents = 1250 });
        var duplicate = await Post<Charge>(client, "/api/idempotency/charge", new { key = safeKey, amountCents = 1250 });
        ledger = await Get<Ledger>(client, "/api/idempotency/ledger");
        Assert.True(duplicate.DuplicateRequest);
        Assert.Equal(unprotectedCount + 1, ledger.Count);

        // Prefix lookup returns identical matches before and after enabling the optional index.
        await Post<JsonElement>(client, "/api/database/mode", new { enabled = false });
        var unindexed = await Post<Query>(client, "/api/database/run", new { search = "order-019" });
        await Post<JsonElement>(client, "/api/database/mode", new { enabled = true });
        var indexed = await Post<Query>(client, "/api/database/run", new { search = "order-019" });
        Assert.False(unindexed.IndexEnabled);
        Assert.True(indexed.IndexEnabled);
        Assert.Equal(unindexed.Matches, indexed.Matches);
        Assert.True(double.IsFinite(unindexed.ElapsedMs) && double.IsFinite(indexed.ElapsedMs));

        // Backpressure admits baseline work and rejects overload above the configured concurrency.
        await Post<JsonElement>(client, "/api/backpressure/mode", new { enabled = false });
        var baseline = await Post<Load>(client, "/api/backpressure/run", new { requests = 50, concurrency = 4 });
        await Post<JsonElement>(client, "/api/backpressure/mode", new { enabled = true });
        var protectedLoad = await Post<Load>(client, "/api/backpressure/run", new { requests = 50, concurrency = 4 });
        Assert.Equal(50, baseline.Accepted);
        Assert.Equal(0, baseline.Rejected);
        Assert.True(protectedLoad.Rejected > 0);
        Assert.Equal(50, protectedLoad.Accepted + protectedLoad.Rejected);

        // Failed message is requeued once, dead-lettered, then explicitly replayed after recovery.
        await Post<JsonElement>(client, "/api/rabbit/mode", new { enabled = true });
        await Post<JsonElement>(client, "/api/rabbit/publish", new { count = 1 });
        var failed = await WaitFor(
            () => Get<RabbitStatus>(client, "/api/rabbit/status"),
            x => x.DeadLettersReady == 1 && x.MessagesRedelivered >= 1,
            "failed delivery to dead-letter queue",
            TimeSpan.FromSeconds(10));
        Assert.Equal(1, failed.MessagesPublished);
        await Post<JsonElement>(client, "/api/rabbit/mode", new { enabled = false });
        var replay = await Post<Replay>(client, "/api/rabbit/replay", new { });
        Assert.Equal(1u, replay.Replayed);
        var recovered = await WaitFor(
            () => Get<RabbitStatus>(client, "/api/rabbit/status"),
            x => x.MessagesProcessed >= 1 && x.EventsReady == 0 && x.DeadLettersReady == 0,
            "replayed message acknowledgement",
            TimeSpan.FromSeconds(10));
        Assert.Equal(1, recovered.MessagesReplayed);
    }

    private static async Task<T> Get<T>(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<T> Post<T>(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{path} returned {(int)response.StatusCode}: {content}");
        return JsonSerializer.Deserialize<T>(content, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private static async Task<T> WaitFor<T>(Func<Task<T>> read, Func<T, bool> condition, string description, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        T? last = default;
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                last = await read();
                if (condition(last)) return last;
            }
            catch (HttpRequestException) { }
            await Task.Delay(250);
        }
        throw new Xunit.Sdk.XunitException($"Timed out waiting for {description}; last value: {JsonSerializer.Serialize(last)}");
    }

    public sealed record Health(string Status);
    public sealed record Ledger(int Count, long TotalCents);
    public sealed record Charge(bool DuplicateRequest, int CommittedEffects);
    public sealed record Query(bool IndexEnabled, int Matches, double ElapsedMs);
    public sealed record Load(int Accepted, int Rejected, double ElapsedMs);
    public sealed record RabbitStatus(bool Connected, uint EventsReady, uint DeadLettersReady, long MessagesPublished, long MessagesProcessed, long MessagesRedelivered, long MessagesReplayed);
    public sealed record Replay(uint Replayed);
}
