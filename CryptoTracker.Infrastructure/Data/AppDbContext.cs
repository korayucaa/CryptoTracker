
using CryptoTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CryptoTracker.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Coin> Coins => Set<Coin>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Coin>()
            .HasIndex(coin => coin.Symbol)
            .IsUnique();
    }
}
