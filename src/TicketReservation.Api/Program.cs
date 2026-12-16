using Microsoft.EntityFrameworkCore;
using TicketReservation.Api.Data;
using TicketReservation.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("Postgres"))
    .UseSeeding(DbSeeder.Seed)
    .UseAsyncSeeding(DbSeeder.SeedAsync));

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
