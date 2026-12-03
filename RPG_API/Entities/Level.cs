using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Game.Domain.Entities;

public enum RoomType
{
    Enemy = 0,      // gevecht
    Treasure = 1,   // schat: beloning wordt direct gegeven
    Rest = 2,       // rustplaats: speler kan één keer rusten
    Boss = 3        // eindbaas: winnen = spel gewonnen
}

// Eén van de tien levels van de kerker. Elk level heeft één ruimte.
public class Level
{
    [Key]
    public int Id { get; set; }

    public int Number { get; set; }

    [MaxLength(60)]
    public required string Name { get; set; }

    [MaxLength(300)]
    public string Description { get; set; } = "";

    public RoomType RoomType { get; set; }

    // Alleen bij RoomType Enemy of Boss.
    [ForeignKey(nameof(Enemy))]
    public int? EnemyId { get; set; }
    public virtual Enemy? Enemy { get; set; }

    // Alleen bij RoomType Treasure.
    public int RewardGold { get; set; }
    public int RewardPotions { get; set; }
    public int RewardAttack { get; set; }
}
