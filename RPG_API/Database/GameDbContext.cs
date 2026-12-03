using Microsoft.EntityFrameworkCore;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Domain;

public class GameDbContext : DbContext
{
    public GameDbContext(DbContextOptions<GameDbContext> options)
        : base(options) { }

    public DbSet<GameEntity> Games { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<Level> Levels { get; set; }
    public DbSet<Enemy> Enemies { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Relatie expliciet vastgelegd: een Game hoort bij precies één Player,
        // een Player kan meerdere Games hebben. Verwijder je een speler,
        // dan verdwijnen zijn games ook (cascade).
        modelBuilder.Entity<GameEntity>()
            .HasOne(g => g.Player)
            .WithMany(p => p.Games)
            .HasForeignKey(g => g.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index op LastPlayedAt: de lijst "opgeslagen games" sorteert hierop.
        modelBuilder.Entity<GameEntity>()
            .HasIndex(g => g.LastPlayedAt);

        // MySQL bewaart geen tijdzone. We slaan altijd UTC op en markeren
        // uitgelezen datums weer als UTC, zodat de console ze goed omrekent
        // naar de lokale tijd.
        modelBuilder.Entity<GameEntity>().Property(g => g.CreatedAt)
            .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        modelBuilder.Entity<GameEntity>().Property(g => g.LastPlayedAt)
            .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        // Een level kan een vijand hebben (n levels -> 1 vijandtype, optioneel).
        // Restrict: een vijand die nog in een level gebruikt wordt, kun je niet verwijderen.
        modelBuilder.Entity<Level>()
            .HasOne(l => l.Enemy)
            .WithMany()
            .HasForeignKey(l => l.EnemyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Elk levelnummer bestaat maar één keer.
        modelBuilder.Entity<Level>()
            .HasIndex(l => l.Number)
            .IsUnique();
    }
}
