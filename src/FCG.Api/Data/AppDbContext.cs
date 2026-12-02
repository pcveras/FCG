using FCG.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FCG.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<UserGame> UserGames => Set<UserGame>();
    public DbSet<Promotion> Promotions => Set<Promotion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.Name).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Game>(entity =>
        {
            entity.HasKey(game => game.Id);
            entity.Property(game => game.Title).HasMaxLength(120).IsRequired();
            entity.Property(game => game.Description).HasMaxLength(2000).IsRequired();
            entity.Property(game => game.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<UserGame>(entity =>
        {
            entity.HasKey(ownership => new { ownership.UserId, ownership.GameId });
            entity.HasOne(ownership => ownership.User).WithMany().HasForeignKey(ownership => ownership.UserId);
            entity.HasOne(ownership => ownership.Game).WithMany().HasForeignKey(ownership => ownership.GameId);
        });

        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.HasKey(promotion => promotion.Id);
            entity.Property(promotion => promotion.Name).HasMaxLength(120).IsRequired();
            entity.Property(promotion => promotion.Description).HasMaxLength(500).IsRequired();
            entity.Property(promotion => promotion.DiscountPercent).HasPrecision(5, 2);
            entity.HasOne(promotion => promotion.Game).WithMany().HasForeignKey(promotion => promotion.GameId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
