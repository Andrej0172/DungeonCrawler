using System.ComponentModel.DataAnnotations;

namespace Game.Domain.Entities;

// Bron: repository (Player.cs). Zelf toegevoegd: [MaxLength] op Name zodat de
// kolom varchar(20) wordt in plaats van longtext.
public class Player
{
    [Key]
    public int Id { get; set; }

    [MaxLength(20)]
    public required string Name { get; set; }

    public int Health { get; set; } = 100;
    public int Attack { get; set; } = 10;
    public int MaxHealth { get; set; } = 100;

    // Navigation property: alle games van deze speler (1 speler -> n games).
    public virtual ICollection<Game> Games { get; set; } = new List<Game>();
}
