namespace TicketReservation.Api.Domain;

public class Seat
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public required string Row { get; set; }
    public int Number { get; set; }
    public decimal Price { get; set; }
}
