namespace TicketReservation.Api.Contracts;

public record EventSummaryDto(int Id, string Name, string Venue, DateTimeOffset StartsAt, int SeatCount);

public record SeatDto(int Id, string Row, int Number, decimal Price);

public record EventDetailsDto(int Id, string Name, string Venue, DateTimeOffset StartsAt, IReadOnlyList<SeatDto> Seats);
