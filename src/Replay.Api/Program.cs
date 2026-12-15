using System.Diagnostics;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Replay") ?? "Host=localhost;Port=5432;Database=replay;Username=replay;Password=replay_dev_only";
if (Uri.TryCreate(connectionString, UriKind.Absolute, out var databaseUri) && (databaseUri.Scheme == "postgres" || databaseUri.Scheme == "postgresql")) {
    var credentials = databaseUri.UserInfo.Split(':', 2);
    var dbBuilder = new NpgsqlConnectionStringBuilder {
        Host = databaseUri.Host,
        Port = databaseUri.Port > 0 ? databaseUri.Port : 5432,
        Database = databaseUri.AbsolutePath.Trim('/'),
        Username = Uri.UnescapeDataString(credentials[0]),
        Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : ""
    };
    foreach (var parameter in databaseUri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)) {
        var pair = parameter.Split('=', 2);
        if (pair.Length == 2 && pair[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase)) dbBuilder.SslMode = Enum.Parse<SslMode>(Uri.UnescapeDataString(pair[1]), true);
    }
    connectionString = dbBuilder.ConnectionString;
}
builder.Services.AddDbContext<ReplayDb>(o => o.UseNpgsql(connectionString));
builder.Services.AddCors();
var disableRateLimit = builder.Configuration.GetValue<bool>("Replay:DisableRateLimit");
if (!disableRateLimit) builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
builder.Services.AddSignalR();
builder.Services.AddSingleton<LabState>();
builder.Services.AddSingleton<RabbitLab>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RabbitLab>());
builder.Services.AddOpenTelemetry().ConfigureResource(r => r.AddService("replay-api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddSource("Replay").AddConsoleExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddConsoleExporter());

var app = builder.Build();
app.UseCors(p => p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod().AllowCredentials());
if (!disableRateLimit) app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapHub<LabHub>("/events");
app.MapGet("/api/status", (LabState state) => new { state.IdempotencyFixed, state.ConsumerFailing, state.BackpressureEnabled, state.DatabaseIndexEnabled, state.MessagesPublished, state.MessagesProcessed, state.MessagesRedelivered });
app.MapPost("/api/reset", async (ReplayDb db, LabState state, RabbitLab rabbit) => {
    await db.Database.EnsureCreatedAsync();
    await db.Ledger.ExecuteDeleteAsync();
    await db.Database.ExecuteSqlRawAsync("DROP INDEX IF EXISTS replay_records_reference_pattern_idx");
    state.IdempotencyFixed = false; state.ConsumerFailing = false; state.BackpressureEnabled = false; state.DatabaseIndexEnabled = false;
    state.MessagesPublished = 0; state.MessagesProcessed = 0; state.MessagesRedelivered = 0; state.MessagesReplayed = 0;
    rabbit.EnsureQueue(); rabbit.ClearQueues();
    if (!await db.Records.AnyAsync()) await Seed(db);
    return Results.Ok(new { message = "Lab reset", seededRecords = await db.Records.CountAsync() });
});

app.MapPost("/api/idempotency/mode", (ModeRequest request, LabState state) => { state.IdempotencyFixed = request.Enabled; return Results.Ok(new { state.IdempotencyFixed }); });
app.MapPost("/api/idempotency/charge", async (ChargeRequest request, ReplayDb db, LabState state) => {
    if (string.IsNullOrWhiteSpace(request.Key) || request.Key.Length > 100) return Results.BadRequest(new { error = "Supply an idempotency key (1–100 characters)." });
    var before = await db.Ledger.CountAsync();
    if (!state.IdempotencyFixed || !await db.Ledger.AnyAsync(x => x.IdempotencyKey == request.Key)) {
        var entry = new LedgerEntry { IdempotencyKey = state.IdempotencyFixed ? request.Key : $"{request.Key}:{Guid.NewGuid():N}", AmountCents = Math.Clamp(request.AmountCents, 1, 100000) };
        db.Ledger.Add(entry);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) {
            if (!state.IdempotencyFixed || !await db.Ledger.AnyAsync(x => x.IdempotencyKey == request.Key)) throw;
            db.Entry(entry).State = EntityState.Detached;
        }
    }
    var after = await db.Ledger.CountAsync();
    return Results.Ok(new { duplicateRequest = after == before, committedEffects = after, amountCents = Math.Clamp(request.AmountCents, 1, 100000), mode = state.IdempotencyFixed ? "protected" : "unprotected" });
});
app.MapGet("/api/idempotency/ledger", async (ReplayDb db) => new { count = await db.Ledger.CountAsync(), totalCents = await db.Ledger.SumAsync(x => (long)x.AmountCents) });

app.MapPost("/api/rabbit/mode", (ModeRequest request, LabState state) => { state.ConsumerFailing = request.Enabled; return Results.Ok(new { state.ConsumerFailing }); });
app.MapPost("/api/rabbit/publish", async (MessageRequest request, RabbitLab rabbit) => {
    var count = Math.Clamp(request.Count, 1, 20);
    for (var i = 0; i < count; i++) await rabbit.PublishAsync($"synthetic-event-{Guid.NewGuid():N}");
    return Results.Ok(new { published = count });
});
app.MapGet("/api/rabbit/status", (RabbitLab rabbit) => rabbit.GetStatus());
app.MapPost("/api/rabbit/replay", (RabbitLab rabbit, LabState state) => {
    if (state.ConsumerFailing) return Results.Conflict(new { error = "Recover the consumer before replaying dead-lettered messages." });
    return Results.Ok(rabbit.ReplayDeadLetters());
});

app.MapPost("/api/database/mode", async (ModeRequest request, ReplayDb db, LabState state) => {
    if (request.Enabled) await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS replay_records_reference_pattern_idx ON \"Records\" (\"Reference\" text_pattern_ops)");
    else await db.Database.ExecuteSqlRawAsync("DROP INDEX IF EXISTS replay_records_reference_pattern_idx");
    state.DatabaseIndexEnabled = request.Enabled;
    return Results.Ok(new { state.DatabaseIndexEnabled });
});
app.MapPost("/api/database/run", async (QueryRequest request, ReplayDb db, LabState state) => {
    var needle = string.IsNullOrWhiteSpace(request.Search) ? "order-1" : request.Search[..Math.Min(request.Search.Length, 40)];
    var timer = Stopwatch.StartNew();
    // The prefix expression is eligible for the text_pattern_ops index; the planner still chooses the actual plan.
    var hits = await db.Records.Where(x => x.Reference.StartsWith(needle)).Take(100).Select(x => x.Id).ToListAsync();
    timer.Stop();
    return Results.Ok(new { indexEnabled = state.DatabaseIndexEnabled, matches = hits.Count, elapsedMs = timer.Elapsed.TotalMilliseconds, seededRecords = await db.Records.CountAsync(), search = needle, query = state.DatabaseIndexEnabled ? "prefix search with text_pattern_ops index" : "prefix search without index" });
});
app.MapPost("/api/backpressure/run", async (LoadRequest request, LabState state) => {
    var count = Math.Clamp(request.Requests, 1, 200);
    var concurrency = Math.Clamp(request.Concurrency, 1, 32);
    using var gate = new SemaphoreSlim(concurrency);
    var accepted = 0; var rejected = 0;
    var sw = Stopwatch.StartNew();
    var tasks = Enumerable.Range(0, count).Select(async _ => {
        if (state.BackpressureEnabled && !await gate.WaitAsync(0)) { Interlocked.Increment(ref rejected); return; }
        if (!state.BackpressureEnabled) await gate.WaitAsync();
        try { await Task.Delay(40); Interlocked.Increment(ref accepted); }
        finally { gate.Release(); }
    });
    await Task.WhenAll(tasks); sw.Stop();
    return Results.Ok(new { requested = count, accepted, rejected, concurrency, elapsedMs = sw.Elapsed.TotalMilliseconds, backpressureEnabled = state.BackpressureEnabled });
});
app.MapPost("/api/backpressure/mode", (ModeRequest request, LabState state) => { state.BackpressureEnabled = request.Enabled; return Results.Ok(new { state.BackpressureEnabled }); });
app.MapFallbackToFile("index.html");

await using (var scope = app.Services.CreateAsyncScope()) {
    var db = scope.ServiceProvider.GetRequiredService<ReplayDb>();
    await db.Database.EnsureCreatedAsync();
    if (!await db.Records.AnyAsync()) await Seed(db);
}
app.Run();

static async Task Seed(ReplayDb db) {
    db.Records.AddRange(Enumerable.Range(1, 20000).Select(i => new LabRecord { Reference = $"order-{i:D6}", Payload = $"synthetic catalog record {i}" }));
    await db.SaveChangesAsync();
}

public sealed class ReplayDb(DbContextOptions<ReplayDb> options) : DbContext(options) {
    public DbSet<LedgerEntry> Ledger => Set<LedgerEntry>();
    public DbSet<LabRecord> Records => Set<LabRecord>();
    protected override void OnModelCreating(ModelBuilder model) {
        model.Entity<LedgerEntry>().HasIndex(x => x.IdempotencyKey).IsUnique();
    }
}
public sealed class LedgerEntry { public long Id { get; set; } public string IdempotencyKey { get; set; } = ""; public int AmountCents { get; set; } public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow; }
public sealed class LabRecord { public long Id { get; set; } public string Reference { get; set; } = ""; public string Payload { get; set; } = ""; }
public sealed class LabState { public volatile bool IdempotencyFixed; public volatile bool ConsumerFailing; public volatile bool BackpressureEnabled; public volatile bool DatabaseIndexEnabled; public long MessagesPublished; public long MessagesProcessed; public long MessagesRedelivered; public long MessagesReplayed; }
public sealed class LabHub : Hub { }
public record ModeRequest(bool Enabled);
public record ChargeRequest(string Key, int AmountCents = 1250);
public record MessageRequest(int Count = 1);
public record QueryRequest(bool Optimized = false, string Search = "order-1");
public record LoadRequest(int Requests = 50, int Concurrency = 4);

public sealed class RabbitLab : BackgroundService {
    private readonly IConfiguration _configuration; private readonly LabState _state; private readonly IHubContext<LabHub> _hub;
    private readonly object _channelLock = new();
    private IConnection? _connection; private IModel? _channel;
    public RabbitLab(IConfiguration configuration, LabState state, IHubContext<LabHub> hub) { _configuration = configuration; _state = state; _hub = hub; }
    public void EnsureQueue() { lock (_channelLock) { try { _channel?.QueueDeclare("replay.dead", durable: true, exclusive: false, autoDelete: false); var args = new Dictionary<string, object> { ["x-dead-letter-exchange"] = "", ["x-dead-letter-routing-key"] = "replay.dead" }; _channel?.QueueDeclare("replay.events", durable: true, exclusive: false, autoDelete: false, arguments: args); } catch { } } }
    public void ClearQueues() { lock (_channelLock) { _channel?.QueuePurge("replay.events"); _channel?.QueuePurge("replay.dead"); } }
    public object GetStatus() { lock (_channelLock) { if (_channel is null) return new { connected = false, eventsReady = 0u, deadLettersReady = 0u, _state.MessagesPublished, _state.MessagesProcessed, _state.MessagesRedelivered, _state.MessagesReplayed }; var events = _channel.QueueDeclarePassive("replay.events"); var dead = _channel.QueueDeclarePassive("replay.dead"); return new { connected = true, eventsReady = events.MessageCount, deadLettersReady = dead.MessageCount, _state.MessagesPublished, _state.MessagesProcessed, _state.MessagesRedelivered, _state.MessagesReplayed }; } }
    public object ReplayDeadLetters() { lock (_channelLock) { if (_channel is null) throw new InvalidOperationException("RabbitMQ is not connected yet."); uint replayed = 0; while (replayed < 20 && _channel.BasicGet("replay.dead", false) is { } delivery) { _channel.BasicPublish("", "replay.events", null, delivery.Body); _channel.BasicAck(delivery.DeliveryTag, false); replayed++; } Interlocked.Add(ref _state.MessagesReplayed, replayed); var events = _channel.QueueDeclarePassive("replay.events"); var dead = _channel.QueueDeclarePassive("replay.dead"); return new { replayed, eventsReady = events.MessageCount, deadLettersReady = dead.MessageCount, _state.MessagesReplayed }; } }
    public Task PublishAsync(string message) { lock (_channelLock) { if (_channel is null) throw new InvalidOperationException("RabbitMQ is not connected yet."); var body = System.Text.Encoding.UTF8.GetBytes(message); _channel.BasicPublish("", "replay.events", null, body); Interlocked.Increment(ref _state.MessagesPublished); } return Task.CompletedTask; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested && _channel is null) {
            try { var factory = new ConnectionFactory { HostName = _configuration["Rabbit:Host"] ?? "localhost", Port = int.TryParse(_configuration["Rabbit:Port"], out var rabbitPort) ? rabbitPort : 5672, UserName = _configuration["Rabbit:User"] ?? "replay", Password = _configuration["Rabbit:Password"] ?? "replay_dev_only" }; _connection = factory.CreateConnection(); _channel = _connection.CreateModel(); EnsureQueue(); _channel.BasicQos(0, 1, false); var consumer = new EventingBasicConsumer(_channel); consumer.Received += async (_, ea) => { if (_state.ConsumerFailing && !ea.Redelivered) { lock (_channelLock) _channel.BasicNack(ea.DeliveryTag, false, true); return; } if (_state.ConsumerFailing) { Interlocked.Increment(ref _state.MessagesRedelivered); lock (_channelLock) _channel.BasicNack(ea.DeliveryTag, false, false); await _hub.Clients.All.SendAsync("scenario", new { type = "rabbit-redelivery", _state.MessagesRedelivered }); return; } Interlocked.Increment(ref _state.MessagesProcessed); lock (_channelLock) _channel.BasicAck(ea.DeliveryTag, false); await _hub.Clients.All.SendAsync("scenario", new { type = "rabbit-processed", _state.MessagesProcessed }); }; _channel.BasicConsume("replay.events", false, consumer); }
            catch { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
        }
    }
    public override void Dispose() { _channel?.Dispose(); _connection?.Dispose(); base.Dispose(); }
}
