using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using StackExchange.Redis;
using TicketReservation.Api.Data;
using TicketReservation.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// Registers IDbContextFactory (used inside cache callbacks) and also AppDbContext as a scoped service.
builder.Services.AddDbContextFactory<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
    .UseSeeding(DbSeeder.Seed)
    .UseAsyncSeeding(DbSeeder.SeedAsync));

// Redis as the L2 (distributed) cache. HybridCache picks it up automatically.
// It is optional: without a connection string only the in-process cache is used.
var useRedis = !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Redis"));
if (useRedis)
{
    builder.Services.AddStackExchangeRedisCache(o =>
    {
        // Read the connection string here, not earlier: test hosts override configuration in builder.Build().
        var redis = ConfigurationOptions.Parse(builder.Configuration.GetConnectionString("Redis")!);

        // If Redis is down, fail fast so that requests fall back to Postgres instead of waiting.
        redis.AbortOnConnectFail = false;             // keep reconnecting in the background
        redis.BacklogPolicy = BacklogPolicy.FailFast; // do not queue commands while disconnected
        redis.ConnectTimeout = 1000;                  // milliseconds
        redis.AsyncTimeout = 500;
        redis.SyncTimeout = 500;

        o.ConfigurationOptions = redis;
        o.InstanceName = "tickets:"; // key prefix in Redis
    });
}

builder.Services.AddHybridCache(o =>
{
    o.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),           // L2 (Redis)
        LocalCacheExpiration = TimeSpan.FromSeconds(30) // L1 (in-process memory)
    };
});

var app = builder.Build();

if (!useRedis)
    app.Logger.LogWarning("Connection string 'Redis' is missing; using only the in-process cache.");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // For this learning project: apply migrations (and the seed) on startup.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.MapEventEndpoints();

app.Run();

// Needed for WebApplicationFactory<Program> in integration tests.
public partial class Program;
