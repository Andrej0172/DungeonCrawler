using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Game.Domain.Entities;

// Bron: repository (Game.cs, uitgekleed). Zelf toegevoegd: CreatedAt en LastPlayedAt,
// zodat de console een lijst met opgeslagen games kan tonen (nieuwste eerst).
public class Game
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Player))]
    public int PlayerId { get; set; }
    public virtual Player Player { get; set; } = null!;

    [MaxLength(100)]
    public string CurrentLocation { get; set; } = "";

    public int CurrentLevel { get; set; } = 1;
    public bool IsFinished { get; set; }
    public bool IsWon { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime LastPlayedAt { get; set; }
}
