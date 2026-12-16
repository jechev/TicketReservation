namespace TicketReservation.Api.Domain;

public class Event
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Venue { get; set; }
    public DateTimeOffset StartsAt { get; set; }

    public List<Seat> Seats { get; set; } = [];
}
