namespace RPG_Console.Models;

// Eigen console-DTO's met dezelfde JSON-velden als de API.
// De console heeft bewust GEEN referentie naar het API-project of de database:
// het enige contract is de JSON.

public record StatusDto(string Message, bool DatabaseOnline, DateTime ServerTime);

public record GameInfoDto(
    string Title,
    string Description,
    int TotalLevels,
    int StartHealth,
    int StartAttack,
    string Version,
    List<string>? Rules);

public record RoomDto(int Number, string Name, string Description, string Type, bool Cleared);

public record EnemyDto(string Name, string Description, int Health, int MaxHealth, int Attack, int Defense);

public record GameDto(
    int Id,
    string PlayerName,
    int Health,
    int MaxHealth,
    int Attack,
    int Defense,
    int Gold,
    int Potions,
    bool IsRaging,
    int CurrentLevel,
    int TotalLevels,
    string CurrentLocation,
    RoomDto? Room,
    EnemyDto? Enemy,
    int Turns,
    int EnemiesDefeated,
    bool IsFinished,
    bool IsWon,
    DateTime LastPlayedAt,
    List<string> AvailableActions,
    List<string> Events,
    string Message);

public record GameSummaryDto(
    int Id,
    string PlayerName,
    int CurrentLevel,
    int Health,
    DateTime LastPlayedAt);

public record HighscoreDto(
    int Rank,
    int GameId,
    string PlayerName,
    bool IsWon,
    int Level,
    int Gold,
    int EnemiesDefeated,
    int Turns,
    int Score);

// Foutformaat van de API (ProblemDetails / ValidationProblemDetails).
public record ProblemDto(
    string? Title,
    string? Detail,
    int? Status,
    Dictionary<string, string[]>? Errors);
