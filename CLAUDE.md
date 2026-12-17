# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

A learning project: seat reservations for events, built in stages. Keep the structure simple (one API project, folders instead of layers) and implement only the stage that was asked for. All repo content (code, comments, docs, seed data) is in English.

## Commands

```bash
docker compose up -d --wait                       # Postgres (5432) and Redis (6379), wait until healthy
dotnet run --project src/TicketReservation.Api    # http://localhost:5287
dotnet build
dotnet test
dotnet test --filter "FullyQualifiedName~ClassName.MethodName"   # single test

dotnet tool restore                               # dotnet-ef is a local tool
dotnet ef migrations add <Name> --project src/TicketReservation.Api --output-dir Data/Migrations

docker compose down -v                            # wipe the database; restart the API afterwards
```

The test project has no tests yet, so `dotnet test` reports "No test is available".

Sample requests are in `src/TicketReservation.Api/TicketReservation.Api.http`.

## Architecture

- **Startup does database work.** In Development only, `Program.cs` calls `MigrateAsync()`, which also runs `DbSeeder` through `UseSeeding`/`UseAsyncSeeding`. The seeder does nothing if any event exists, so changes to seed data only show up after wiping the database. Postgres must be reachable before the API starts.
- **Reads go through `HybridCache`**, not straight to EF Core: L1 in memory (30 s), then L2 in Redis (5 min, keys prefixed `tickets:`). Endpoints in `Endpoints/` project entities to the records in `Contracts/`, and those DTOs are what gets cached, so changing a DTO's shape affects entries already in Redis.
- **Nothing invalidates the cache yet.** Any endpoint that changes events or seats must call `RemoveByTagAsync("events")`, or remove both `events:list` and `events:{id}` by key. Direct database edits can stay invisible for up to 5 minutes.
- **Cache callbacks must not capture a request-scoped `AppDbContext`.** Concurrent requests share one callback run, which can outlive the request that started it. Create a context inside the callback with `IDbContextFactory<AppDbContext>`.
- **Missing events are deliberately not cached**, so random ids cannot fill Redis. The callback throws for them, because `HybridCache` would store a returned `null`.
- **Reads must work without Redis.** `Program.cs` sets short timeouts and `BacklogPolicy.FailFast` so they fall back to Postgres quickly.
- **Connection strings** (`Postgres`, `Redis`) exist only in `appsettings.Development.json`. `Redis` is optional: without it the app logs a warning and uses only L1. Read them lazily (inside the options callbacks), because `WebApplicationFactory` overrides are applied only at `builder.Build()`.
- `Program` is declared `public partial` for `WebApplicationFactory<Program>` in future integration tests.
- The explicit `Microsoft.EntityFrameworkCore.Relational` reference in the API project is intentional: it keeps EF Core versions aligned with the test project (MSB3277).

## Planned design (not implemented)

- **Holds:** a seat is held for 10 minutes by a Redis key with a TTL. Holding several seats is all-or-nothing through an atomic Lua script. The duration is configurable so tests can shorten it.
- **Bookings:** confirming a hold writes to Postgres, where a unique index on (EventId, SeatId) is the final guard against double booking; a violation maps to 409.
- **Seat status** is derived (booked in Postgres, held in Redis), not stored as a column on `Seat`.
- **Tests:** xUnit integration tests with Testcontainers for Postgres and Redis.
