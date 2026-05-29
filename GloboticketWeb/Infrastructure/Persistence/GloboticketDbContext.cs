namespace GloboticketWeb.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using GloboticketWeb.Domain.Entities;

/// <summary>
/// EF Core DbContext for Globoticket
/// </summary>
public sealed class GloboticketDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Event> Events => Set<Event>();

    public GloboticketDbContext(DbContextOptions<GloboticketDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Order aggregate
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);

            // Configure CustomerInfo value object as owned entity
            entity.OwnsOne(o => o.CustomerInfo, ci =>
            {
                ci.Property(c => c.FirstName).HasMaxLength(100).IsRequired();
                ci.Property(c => c.LastName).HasMaxLength(100).IsRequired();
                ci.Property(c => c.Email).HasMaxLength(200).IsRequired();
            });

            // Configure PaymentInfo value object as owned entity
            entity.OwnsOne(o => o.PaymentInfo, pi =>
            {
                pi.Property(p => p.PaymentMethod).HasMaxLength(50).IsRequired();
                pi.Property(p => p.CreditCardNumber).HasMaxLength(20);
                pi.Property(p => p.CreditCardType).HasMaxLength(50);
                pi.Property(p => p.CreditCardName).HasMaxLength(100);
                pi.Property(p => p.PaypalAddress).HasMaxLength(200);
                pi.Property(p => p.GooglePayEmail).HasMaxLength(200);
            });

            // Configure TotalAmount value object as owned entity
            entity.OwnsOne(o => o.TotalAmount, m =>
            {
                m.Property(x => x.Amount).HasColumnName("TotalAmount").HasPrecision(18, 2);
                m.Property(x => x.Currency).HasColumnName("Currency").HasMaxLength(3);
            });

            entity.Property(o => o.DiscountCode).HasMaxLength(50);
            entity.Property(o => o.Status).IsRequired();
            entity.Property(o => o.CreatedAt).IsRequired();

            // Configure collection of order lines
            entity.HasMany<OrderLine>()
                .WithOne()
                .HasForeignKey("OrderId")
                .OnDelete(DeleteBehavior.Cascade);

            // Ignore domain events
            entity.Ignore(o => o.DomainEvents);
        });

        // Configure OrderLine entity
        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(ol => ol.EventId).IsRequired();
            entity.Property(ol => ol.EventName).HasMaxLength(200).IsRequired();
            entity.Property(ol => ol.NumberOfSeats).IsRequired();

            // Configure Money value objects
            entity.OwnsOne(ol => ol.PricePerSeat, m =>
            {
                m.Property(x => x.Amount).HasColumnName("PricePerSeat").HasPrecision(18, 2);
                m.Property(x => x.Currency).HasColumnName("PricePerSeatCurrency").HasMaxLength(3);
            });

            entity.OwnsOne(ol => ol.TotalPrice, m =>
            {
                m.Property(x => x.Amount).HasColumnName("TotalPrice").HasPrecision(18, 2);
                m.Property(x => x.Currency).HasColumnName("TotalPriceCurrency").HasMaxLength(3);
            });

            // Ignore domain events
            entity.Ignore(ol => ol.DomainEvents);
        });

        // Configure Event entity
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.TicketPrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.Artist).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Date).IsRequired();
            entity.Property(e => e.Venue).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ImageUrl).HasMaxLength(500).IsRequired();
            entity.Property(e => e.TotalSeats).IsRequired();
            entity.Property(e => e.AvailableSeats).IsRequired();

            // Ignore domain events
            entity.Ignore(e => e.DomainEvents);
        });
    }
}
