# TicketReservation

A learning project: an ASP.NET Core minimal API for browsing events and their seats, built step by step.

## Tech stack

- .NET 10, ASP.NET Core minimal APIs
- PostgreSQL 17 with Entity Framework Core (Npgsql)
- Redis 7 as a distributed cache behind `HybridCache`
- Docker Compose for local infrastructure
- xUnit for tests

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) with Docker Compose

### Run

```bash
# Start PostgreSQL and Redis
docker compose up -d

# Run the API
dotnet run --project src/TicketReservation.Api
```

The API listens on `http://localhost:5287`.

In the `Development` environment, migrations run automatically at startup. If the database has no events, test data is seeded: one event with rows A–C of 5 seats each.

The connection strings in `appsettings.Development.json` and the credentials in `docker-compose.yml` (`app` / `app`) are for local development only.

### Reset local data

```bash
docker compose down -v   # removes the Postgres volume (Redis data is not persisted)
docker compose up -d
```

## API

| Method | Route | Description |
|---|---|---|
| GET | `/events` | All events, ordered by start time, with seat counts |
| GET | `/events/{id}` | One event with its seats; `404` if it does not exist |
| GET | `/openapi/v1.json` | OpenAPI document (Development only) |

Sample requests are in `src/TicketReservation.Api/TicketReservation.Api.http`.

## Caching

Both `/events` endpoints read through `HybridCache`:

- **L1**: in-process memory, 30 seconds.
- **L2**: Redis, 5 minutes. Keys are prefixed with `tickets:`, for example `tickets:events:list` and `tickets:events:1`.

A `404` for a missing event is cached too.

Entries are tagged (`events`, `event:{id}`) so they can be invalidated with `RemoveByTagAsync` once events can change.

Each cache miss is logged as `Cache miss: {Key}`.

To inspect the cache:

```bash
docker compose exec redis redis-cli KEYS "tickets:*"
docker compose exec redis redis-cli TTL "tickets:events:list"
```

## Project structure

```
src/TicketReservation.Api/
  Contracts/    DTOs returned by the API
  Data/         AppDbContext, seeder, EF Core migrations
  Domain/       Entities (Event, Seat)
  Endpoints/    Minimal API endpoint mappings
  Program.cs    Service registration and startup
tests/TicketReservation.Tests/   xUnit test project
docker-compose.yml               PostgreSQL + Redis
```

## Database migrations

The EF Core CLI is a local tool:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TicketReservation.Api
```

## Tests

```bash
dotnet test
```
