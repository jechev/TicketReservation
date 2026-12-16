using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using TicketReservation.Api.Data;
using TicketReservation.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
    .UseSeeding(DbSeeder.Seed)
    .UseAsyncSeeding(DbSeeder.SeedAsync));

// Redis as the L2 (distributed) cache. HybridCache picks it up automatically.
builder.Services.AddStackExchangeRedisCache(o =>
{
    o.Configuration = builder.Configuration.GetConnectionString("Redis");
    o.InstanceName = "tickets:"; // key prefix in Redis
});

builder.Services.AddHybridCache(o =>
{
    o.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),           // L2 (Redis)
        LocalCacheExpiration = TimeSpan.FromSeconds(30) // L1 (in-process memory)
    };
});

var app = builder.Build();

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
