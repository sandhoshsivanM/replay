using System.Diagnostics;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Replay");
if (string.IsNullOrWhiteSpace(connectionString)) connectionString = builder.Configuration["DATABASE_URL"];
if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Configure ConnectionStrings:Replay or DATABASE_URL.");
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
        if (pair.Length != 2) continue;
        var key = Uri.UnescapeDataString(pair[0]); var value = Uri.UnescapeDataString(pair[1]);
        if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase)) dbBuilder.SslMode = value.Equals("require", StringComparison.OrdinalIgnoreCase) ? SslMode.VerifyFull : Enum.Parse<SslMode>(value.Replace("-", "", StringComparison.Ordinal), true);
        else if (key.Equals("channel_binding", StringComparison.OrdinalIgnoreCase)) dbBuilder["Channel Binding"] = value;
        else if (key.Equals("connect_timeout", StringComparison.OrdinalIgnoreCase)) dbBuilder.Timeout = int.Parse(value);
    }
    connectionString = dbBuilder.ConnectionString;
}
var hosted = builder.Environment.IsProduction();
var postgresSettings = new NpgsqlConnectionStringBuilder(connectionString);
if (hosted && postgresSettings.SslMode != SslMode.VerifyFull)
    throw new InvalidOperationException("Production PostgreSQL connections must use SSL Mode=VerifyFull to encrypt and validate the server certificate and hostname.");
var rabbitUrlSetting = builder.Configuration["Rabbit:Url"];
if (hosted && (!Uri.TryCreate(rabbitUrlSetting, UriKind.Absolute, out var hostedRabbitUri) || hostedRabbitUri.Scheme != "amqps"))
    throw new InvalidOperationException("Set Rabbit__Url to an AMQPS connection URL in production.");
builder.Services.AddDbContext<ReplayDb>(o => o.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));
builder.Services.AddCors();
var demoPassword = builder.Configuration["Replay:DemoPassword"];
if (string.IsNullOrWhiteSpace(demoPassword)) throw new InvalidOperationException("Set Replay__DemoPassword before starting the API.");
if (hosted && demoPassword.Length < 32) throw new InvalidOperationException("Use a demo passphrase with at least 32 characters in production.");
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options => {
    options.Cookie.Name = "replay.demo";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = hosted ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
});
var disableRateLimit = builder.Configuration.GetValue<bool>("Replay:DisableRateLimit");
if (!disableRateLimit) builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    var perInstance = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
        RateLimitPartition.GetFixedWindowLimiter("instance", _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 180,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    var perSession = PartitionedRateLimiter.Create<HttpContext, string>(context => {
        var cookie = context.Request.Cookies["replay.demo"];
        var partition = cookie is null
            ? context.Connection.RemoteIpAddress?.ToString() ?? "unknown"
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cookie)));
        return RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions {
            PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true
        });
    });
    options.GlobalLimiter = PartitionedRateLimiter.CreateChained(perInstance, perSession);
});
// Render terminates TLS at its proxy and appends the client address to X-Forwarded-For.
// Trust only the last hop so rate-limit partitions use the real client IP without accepting spoofed earlier entries.
if (hosted) builder.Services.Configure<ForwardedHeadersOptions>(options => {
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddSignalR();
builder.Services.AddSingleton<LabState>();
builder.Services.AddSingleton<RabbitLab>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RabbitLab>());
builder.Services.AddOpenTelemetry().ConfigureResource(r => r.AddService("replay-api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddSource("Replay").AddConsoleExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddConsoleExporter());

var app = builder.Build();
if (hosted) app.UseForwardedHeaders();
// The hosted UI is same-origin; the cross-origin dev server is allowed only outside Production.
else app.UseCors(p => p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod().AllowCredentials());
if (!disableRateLimit) app.UseRateLimiter();
app.UseAuthentication();
app.Use(async (context, next) => {
    var isSessionRoute = context.Request.Path.Equals("/api/session", StringComparison.OrdinalIgnoreCase);
    var isProtected = context.Request.Path.StartsWithSegments("/api") && !isSessionRoute || context.Request.Path.StartsWithSegments("/events");
    if (isProtected && context.User.Identity?.IsAuthenticated != true) { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return; }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/session", (HttpContext context) => Results.Ok(new { authenticated = context.User.Identity?.IsAuthenticated == true }));
app.MapPost("/api/session", async (DemoLogin login, HttpContext context) => {
    var candidateHash = SHA256.HashData(Encoding.UTF8.GetBytes(login.Password ?? ""));
    var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(demoPassword));
    if (!CryptographicOperations.FixedTimeEquals(candidateHash, expectedHash)) return Results.Unauthorized();
    var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "replay-demo")], CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Ok(new { authenticated = true });
});
app.MapDelete("/api/session", async (HttpContext context) => { await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return Results.NoContent(); });
app.MapHub<LabHub>("/events");
app.MapGet("/api/status", (LabState state) => new { state.IdempotencyFixed, state.ConsumerFailing, state.BackpressureEnabled, state.DatabaseIndexEnabled, state.MessagesPublished, state.MessagesProcessed, state.MessagesRedelivered });
app.MapPost("/api/reset", async (ReplayDb db, LabState state, RabbitLab rabbit) => {
    await EnsureSchema(db);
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
    for (var attempt = 1; ; attempt++) {
        try {
            await EnsureSchema(db); if (!await db.Records.AnyAsync()) await Seed(db);
            // The optional index persists in PostgreSQL across restarts (e.g. Render free-tier spin-down), while LabState is
            // process-local. Read the real index state so an "index off" run never silently uses a leftover index.
            app.Services.GetRequiredService<LabState>().DatabaseIndexEnabled = await db.Database
                .SqlQueryRaw<bool>("SELECT to_regclass('public.replay_records_reference_pattern_idx') IS NOT NULL AS \"Value\"").SingleAsync();
            break;
        }
        catch when (attempt < 12) { await Task.Delay(TimeSpan.FromSeconds(Math.Min(attempt * 2, 10))); }
    }
}
app.Run();

// EnsureCreated skips table creation when the database already holds any table
// (for example a shared Neon database with a neon_auth schema), so create REPLAY's tables explicitly.
static async Task EnsureSchema(ReplayDb db) {
    if (await db.Database.EnsureCreatedAsync()) return;
    var exists = await db.Database.SqlQueryRaw<bool>("SELECT to_regclass('public.\"Records\"') IS NOT NULL AS \"Value\"").SingleAsync();
    if (!exists) await db.GetService<IRelationalDatabaseCreator>().CreateTablesAsync();
}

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
public record DemoLogin(string? Password);

public sealed class RabbitLab : BackgroundService {
    private readonly IConfiguration _configuration; private readonly LabState _state; private readonly IHubContext<LabHub> _hub;
    private readonly object _channelLock = new();
    private IConnection? _connection; private IModel? _channel;
    public RabbitLab(IConfiguration configuration, LabState state, IHubContext<LabHub> hub) { _configuration = configuration; _state = state; _hub = hub; }
    public void EnsureQueue() { lock (_channelLock) { try { _channel?.QueueDeclare("replay.dead", durable: true, exclusive: false, autoDelete: false); var args = new Dictionary<string, object> { ["x-dead-letter-exchange"] = "", ["x-dead-letter-routing-key"] = "replay.dead" }; _channel?.QueueDeclare("replay.events", durable: true, exclusive: false, autoDelete: false, arguments: args); } catch { } } }
    public void ClearQueues() { lock (_channelLock) { if (_channel is not { IsOpen: true }) return; _channel.QueuePurge("replay.events"); _channel.QueuePurge("replay.dead"); } }
    public object GetStatus() { lock (_channelLock) { if (_channel is not { IsOpen: true }) return new { connected = false, eventsReady = 0u, deadLettersReady = 0u, _state.MessagesPublished, _state.MessagesProcessed, _state.MessagesRedelivered, _state.MessagesReplayed }; var events = _channel.QueueDeclarePassive("replay.events"); var dead = _channel.QueueDeclarePassive("replay.dead"); return new { connected = true, eventsReady = events.MessageCount, deadLettersReady = dead.MessageCount, _state.MessagesPublished, _state.MessagesProcessed, _state.MessagesRedelivered, _state.MessagesReplayed }; } }
    public object ReplayDeadLetters() { lock (_channelLock) { if (_channel is null || !_channel.IsOpen) throw new InvalidOperationException("RabbitMQ is reconnecting; try again shortly."); uint replayed = 0; while (replayed < 20 && _channel.BasicGet("replay.dead", false) is { } delivery) { var properties = _channel.CreateBasicProperties(); properties.Persistent = true; _channel.BasicPublish("", "replay.events", properties, delivery.Body); _channel.BasicAck(delivery.DeliveryTag, false); replayed++; } Interlocked.Add(ref _state.MessagesReplayed, replayed); var events = _channel.QueueDeclarePassive("replay.events"); var dead = _channel.QueueDeclarePassive("replay.dead"); return new { replayed, eventsReady = events.MessageCount, deadLettersReady = dead.MessageCount, _state.MessagesReplayed }; } }
    public Task PublishAsync(string message) { lock (_channelLock) { if (_channel is null || !_channel.IsOpen) throw new InvalidOperationException("RabbitMQ is reconnecting; try again shortly."); var body = System.Text.Encoding.UTF8.GetBytes(message); var properties = _channel.CreateBasicProperties(); properties.Persistent = true; _channel.BasicPublish("", "replay.events", properties, body); Interlocked.Increment(ref _state.MessagesPublished); } return Task.CompletedTask; }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested && _channel is null) {
            try { var url = _configuration["Rabbit:Url"]; var factory = new ConnectionFactory { AutomaticRecoveryEnabled = true, TopologyRecoveryEnabled = true, NetworkRecoveryInterval = TimeSpan.FromSeconds(5), RequestedHeartbeat = TimeSpan.FromSeconds(30) }; if (!string.IsNullOrWhiteSpace(url)) { factory.Uri = new Uri(url); if (factory.Uri.Scheme != "amqps" && _configuration["ASPNETCORE_ENVIRONMENT"] == "Production") throw new InvalidOperationException("Hosted RabbitMQ connections must use AMQPS."); } else { factory.HostName = _configuration["Rabbit:Host"] ?? "localhost"; factory.Port = int.TryParse(_configuration["Rabbit:Port"], out var rabbitPort) ? rabbitPort : 5672; factory.UserName = _configuration["Rabbit:User"] ?? "replay"; factory.Password = _configuration["Rabbit:Password"] ?? ""; } _connection = factory.CreateConnection(); _channel = _connection.CreateModel(); EnsureQueue(); _channel.BasicQos(0, 1, false); var consumer = new EventingBasicConsumer(_channel); consumer.Received += async (_, ea) => { if (_state.ConsumerFailing && !ea.Redelivered) { lock (_channelLock) _channel.BasicNack(ea.DeliveryTag, false, true); return; } if (_state.ConsumerFailing) { Interlocked.Increment(ref _state.MessagesRedelivered); lock (_channelLock) _channel.BasicNack(ea.DeliveryTag, false, false); await _hub.Clients.All.SendAsync("scenario", new { type = "rabbit-redelivery", _state.MessagesRedelivered }); return; } Interlocked.Increment(ref _state.MessagesProcessed); lock (_channelLock) _channel.BasicAck(ea.DeliveryTag, false); await _hub.Clients.All.SendAsync("scenario", new { type = "rabbit-processed", _state.MessagesProcessed }); }; _channel.BasicConsume("replay.events", false, consumer); }
            catch { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
        }
    }
    public override void Dispose() { _channel?.Dispose(); _connection?.Dispose(); base.Dispose(); }
}
