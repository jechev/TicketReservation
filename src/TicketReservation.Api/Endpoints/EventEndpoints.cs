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
        AppDbContext db, HybridCache cache, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        const string key = "events:list";

        var events = await cache.GetOrCreateAsync(
            key,
            async token =>
            {
                // Runs only on a cache miss (the entry is in neither L1 nor Redis).
                loggerFactory.CreateLogger(LoggerCategory).LogInformation("Cache miss: {Key}", key);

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
        int id, AppDbContext db, HybridCache cache, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var key = $"events:{id}";

        // null (a non-existent event) is cached too, i.e. short-lived negative caching.
        // This is safe while there is no endpoint for creating events. Once there is,
        // we will invalidate with RemoveByTagAsync("events").
        var ev = await cache.GetOrCreateAsync<EventDetailsDto?>(
            key,
            async token =>
            {
                loggerFactory.CreateLogger(LoggerCategory).LogInformation("Cache miss: {Key}", key);

                return await db.Events
                    .AsNoTracking()
                    .Where(e => e.Id == id)
                    .Select(e => new EventDetailsDto(
                        e.Id, e.Name, e.Venue, e.StartsAt,
                        e.Seats
                            .OrderBy(s => s.Row).ThenBy(s => s.Number)
                            .Select(s => new SeatDto(s.Id, s.Row, s.Number, s.Price))
                            .ToList()))
                    .FirstOrDefaultAsync(token);
            },
            tags: ["events", $"event:{id}"],
            cancellationToken: ct);

        return ev is null ? TypedResults.NotFound() : TypedResults.Ok(ev);
    }
}
