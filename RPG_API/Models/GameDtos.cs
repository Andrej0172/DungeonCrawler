using System.ComponentModel.DataAnnotations;

namespace Game.Api.Models;

// DTO's: het afgesproken JSON-formaat tussen console en API.
// Entities (database) gaan nooit rechtstreeks naar de console.

public class StartGameRequest
{
    // Validatie gebeurt automatisch door [ApiController]:
    // een ongeldige naam geeft 400 Bad Request met een duidelijke melding.
    [Required(ErrorMessage = "Een spelernaam is verplicht.")]
    [StringLength(20, MinimumLength = 2,
        ErrorMessage = "De naam moet tussen de 2 en 20 tekens lang zijn.")]
    [RegularExpression(@"^[\p{L}][\p{L} '\-]*$",
        ErrorMessage = "De naam mag alleen letters, spaties, - en ' bevatten en moet met een letter beginnen.")]
    public required string PlayerName { get; set; }
}

// Volledige toestand van een game: alles wat de console nodig heeft om het
// scherm te tekenen en te bepalen welke acties de speler kan kiezen.
public class GameResponse
{
    public int Id { get; set; }
    public string PlayerName { get; set; } = "";

    // Speler
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Gold { get; set; }
    public int Potions { get; set; }
    public bool IsRaging { get; set; }

    // Voortgang
    public int CurrentLevel { get; set; }
    public int TotalLevels { get; set; }
    public string CurrentLocation { get; set; } = "";
    public RoomResponse? Room { get; set; }
    public EnemyResponse? Enemy { get; set; }
    public int Turns { get; set; }
    public int EnemiesDefeated { get; set; }
    public bool IsFinished { get; set; }
    public bool IsWon { get; set; }
    public DateTime LastPlayedAt { get; set; }

    // Wat kan de speler nu doen? Bijv. ["attack", "potion"]
    public List<string> AvailableActions { get; set; } = new();

    // Wat is er bij de laatste actie gebeurd? (verhaal voor de console)
    public List<string> Events { get; set; } = new();

    public string Message { get; set; } = "";
}

public class RoomResponse
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";       // "Enemy", "Treasure", "Rest", "Boss"
    public bool Cleared { get; set; }
}

public class EnemyResponse
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
}

// Korte samenvatting voor de lijst met opgeslagen games.
public class GameSummaryResponse
{
    public int Id { get; set; }
    public string PlayerName { get; set; } = "";
    public int CurrentLevel { get; set; }
    public int Health { get; set; }
    public DateTime LastPlayedAt { get; set; }
}

public class HighscoreResponse
{
    public int Rank { get; set; }
    public int GameId { get; set; }
    public string PlayerName { get; set; } = "";
    public bool IsWon { get; set; }
    public int Level { get; set; }
    public int Gold { get; set; }
    public int EnemiesDefeated { get; set; }
    public int Turns { get; set; }
    public int Score { get; set; }
}

// Week 2: spelinformatie die een speler vooraf nodig heeft.
public class GameInfoResponse
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int TotalLevels { get; set; }
    public int StartHealth { get; set; }
    public int StartAttack { get; set; }
    public string Version { get; set; } = "";
    public List<string> Rules { get; set; } = new();
}

public class StatusResponse
{
    public string Message { get; set; } = "";
    public bool DatabaseOnline { get; set; }
    public DateTime ServerTime { get; set; }
}
