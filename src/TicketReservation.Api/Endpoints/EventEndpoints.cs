using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using TicketReservation.Api.Contracts;
using TicketReservation.Api.Data;

namespace TicketReservation.Api.Endpoints;

public static class EventEndpoints
{
    private const string LoggerCategory = "TicketReservation.Api.Endpoints.EventEndpoints";

    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/events").WithTags("Events");

        group.MapGet("/", GetEvents);
        group.MapGet("/{id:int}", GetEvent);

        return app;
    }

    private static async Task<Ok<List<EventSummaryDto>>> GetEvents(
        IDbContextFactory<AppDbContext> dbFactory, HybridCache cache, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        const string key = "events:list";

        var events = await cache.GetOrCreateAsync(
            key,
            async token =>
            {
                // Runs only on a cache miss (the entry is in neither L1 nor Redis).
                loggerFactory.CreateLogger(LoggerCategory).LogInformation("Cache miss: {Key}", key);

                // Concurrent requests share one run of this callback, and it can outlive the request
                // that started it. So it creates its own DbContext instead of using a request-scoped one.
                await using var db = await dbFactory.CreateDbContextAsync(token);

                return await db.Events
                    .AsNoTracking()
                    .OrderBy(e => e.StartsAt)
                    .Select(e => new EventSummaryDto(e.Id, e.Name, e.Venue, e.StartsAt, e.Seats.Count))
                    .ToListAsync(token);
            },
            tags: ["events"],
            cancellationToken: ct);

        return TypedResults.Ok(events);
    }

    private static async Task<Results<Ok<EventDetailsDto>, NotFound>> GetEvent(
        int id, IDbContextFactory<AppDbContext> dbFactory, HybridCache cache, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var key = $"events:{id}";

        try
        {
            var ev = await cache.GetOrCreateAsync<EventDetailsDto?>(
                key,
                async token =>
                {
                    loggerFactory.CreateLogger(LoggerCategory).LogInformation("Cache miss: {Key}", key);

                    await using var db = await dbFactory.CreateDbContextAsync(token);

                    var found = await db.Events
                        .AsNoTracking()
                        .Where(e => e.Id == id)
                        .Select(e => new EventDetailsDto(
                            e.Id, e.Name, e.Venue, e.StartsAt,
                            e.Seats
                                .OrderBy(s => s.Row).ThenBy(s => s.Number)
                                .Select(s => new SeatDto(s.Id, s.Row, s.Number, s.Price))
                                .ToList()))
                        .FirstOrDefaultAsync(token);

                    // HybridCache stores whatever is returned, even null, but not exceptions. Throwing keeps
                    // missing events out of the cache, so requests for random ids cannot fill Redis.
                    return found ?? throw new EventNotFoundException();
                },
                tags: ["events"],
                cancellationToken: ct);

            // Redis may still hold a null written by an earlier version.
            return ev is null ? TypedResults.NotFound() : TypedResults.Ok(ev);
        }
        catch (EventNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    private sealed class EventNotFoundException : Exception;
}
