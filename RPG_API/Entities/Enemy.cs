using System.ComponentModel.DataAnnotations;

namespace Game.Domain.Entities;

// Een vijandtype (bijv. "Reuzenrat"). De gegevens komen uit de seeddata (DbSeeder).
// De actuele levenspunten tijdens een gevecht staan op Game.CurrentEnemyHealth,
// zodat meerdere spelers tegelijk tegen hetzelfde vijandtype kunnen vechten.
public class Enemy
{
    [Key]
    public int Id { get; set; }

    [MaxLength(50)]
    public required string Name { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = "";

    public int Health { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int GoldReward { get; set; }
}
