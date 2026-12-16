using Microsoft.EntityFrameworkCore;
using TicketReservation.Api.Domain;

namespace TicketReservation.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Venue).HasMaxLength(200);
        });

        modelBuilder.Entity<Seat>(s =>
        {
            s.Property(x => x.Row).HasMaxLength(5);
            s.Property(x => x.Price).HasPrecision(10, 2);

            s.HasOne(x => x.Event)
             .WithMany(e => e.Seats)
             .HasForeignKey(x => x.EventId)
             .OnDelete(DeleteBehavior.Cascade);

            // The same seat (row + number) cannot exist twice within one event.
            s.HasIndex(x => new { x.EventId, x.Row, x.Number }).IsUnique();
        });
    }
}
