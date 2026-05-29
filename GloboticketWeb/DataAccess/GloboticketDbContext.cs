using GloboticketWeb.Models;
using Microsoft.EntityFrameworkCore;

public class GloboticketDbContext : DbContext
{
    public DbSet<Event> Events { get; set; }
    public DbSet<Order> Orders { get; set; }

    public string DbPath { get; }

    public GloboticketDbContext()
    {
        var folder = Environment.SpecialFolder.LocalApplicationData;
        var path = Environment.GetFolderPath(folder);
        DbPath = System.IO.Path.Join(path, "globoticket.db");
    }

    // Constructor for testing with in-memory database
    public GloboticketDbContext(DbContextOptions<GloboticketDbContext> options)
        : base(options)
    {
        DbPath = ":memory:";
    }

    // The following configures EF to create a Sqlite database file in the
    // special "local" folder for your platform.
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
        {
            options.UseSqlite($"Data Source={DbPath}");
        }
    }
}
