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

public class GameResponse
{
    public int Id { get; set; }
    public string PlayerName { get; set; } = "";
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int Attack { get; set; }
    public int CurrentLevel { get; set; }
    public int TotalLevels { get; set; }
    public string CurrentLocation { get; set; } = "";
    public bool IsFinished { get; set; }
    public bool IsWon { get; set; }
    public DateTime LastPlayedAt { get; set; }
    public string Message { get; set; } = "";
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

// Week 2: spelinformatie die een speler vooraf nodig heeft.
public class GameInfoResponse
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int TotalLevels { get; set; }
    public int StartHealth { get; set; }
    public int StartAttack { get; set; }
    public string Version { get; set; } = "";
}

public class StatusResponse
{
    public string Message { get; set; } = "";
    public bool DatabaseOnline { get; set; }
    public DateTime ServerTime { get; set; }
}
