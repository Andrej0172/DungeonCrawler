using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Game.Domain.Entities;

// Bron: repository (Game.cs, uitgekleed). Zelf toegevoegd: alles onder "Toestand"
// en de tijdstempels.
public class Game
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Player))]
    public int PlayerId { get; set; }
    public virtual Player Player { get; set; } = null!;

    [MaxLength(100)]
    public string CurrentLocation { get; set; } = "";

    // 0 = ingang van de kerker, 1 t/m 10 = levels.
    public int CurrentLevel { get; set; } = 1;
    public bool IsFinished { get; set; }
    public bool IsWon { get; set; }

    // --- Toestand ---

    // Levenspunten van de vijand in het huidige gevecht. null = geen gevecht.
    public int? CurrentEnemyHealth { get; set; }

    // Is de ruimte van het huidige level afgerond? Alleen dan mag je verder.
    public bool RoomCleared { get; set; }

    // Al gerust in deze rustplaats? (max. één keer per rustplaats)
    public bool HasRested { get; set; }

    public int Turns { get; set; }
    public int EnemiesDefeated { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime LastPlayedAt { get; set; }
}
