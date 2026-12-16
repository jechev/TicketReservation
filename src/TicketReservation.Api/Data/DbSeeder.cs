using Microsoft.EntityFrameworkCore;
using TicketReservation.Api.Domain;

namespace TicketReservation.Api.Data;

/// <summary>
/// Test data. Called from UseSeeding/UseAsyncSeeding, i.e. after Database.Migrate().
/// Idempotent: does nothing if any events already exist.
/// </summary>
public static class DbSeeder
{
    public static void Seed(DbContext db, bool _) =>
        SeedAsync(db, _, CancellationToken.None).GetAwaiter().GetResult();

    public static async Task SeedAsync(DbContext db, bool _, CancellationToken ct)
    {
        var events = db.Set<Event>();
        if (await events.AnyAsync(ct)) return;

        var concert = new Event
        {
            Name = "Concert of the Year",
            Venue = "Hall 1, NDK",
            StartsAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(30).AddHours(18), TimeSpan.Zero)
        };

        // Rows A–C with 5 seats each; row A is the most expensive.
        var prices = new Dictionary<string, decimal> { ["A"] = 80m, ["B"] = 60m, ["C"] = 40m };
        foreach (var (row, price) in prices)
            for (var n = 1; n <= 5; n++)
                concert.Seats.Add(new Seat { Row = row, Number = n, Price = price });

        events.Add(concert);
        await db.SaveChangesAsync(ct);
    }
}
