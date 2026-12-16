using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TicketReservation.Api.Contracts;
using TicketReservation.Api.Data;

namespace TicketReservation.Api.Endpoints;

public static class EventEndpoints
{
    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/events").WithTags("Events");

        group.MapGet("/", GetEvents);
        group.MapGet("/{id:int}", GetEvent);

        return app;
    }

    private static async Task<Ok<List<EventSummaryDto>>> GetEvents(AppDbContext db, CancellationToken ct)
    {
        var events = await db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventSummaryDto(e.Id, e.Name, e.Venue, e.StartsAt, e.Seats.Count))
            .ToListAsync(ct);

        return TypedResults.Ok(events);
    }

    private static async Task<Results<Ok<EventDetailsDto>, NotFound>> GetEvent(int id, AppDbContext db, CancellationToken ct)
    {
        var ev = await db.Events
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EventDetailsDto(
                e.Id, e.Name, e.Venue, e.StartsAt,
                e.Seats
                    .OrderBy(s => s.Row).ThenBy(s => s.Number)
                    .Select(s => new SeatDto(s.Id, s.Row, s.Number, s.Price))
                    .ToList()))
            .FirstOrDefaultAsync(ct);

        return ev is null ? TypedResults.NotFound() : TypedResults.Ok(ev);
    }
}
