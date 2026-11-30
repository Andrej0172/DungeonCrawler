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
    string Version);

public record GameDto(
    int Id,
    string PlayerName,
    int Health,
    int MaxHealth,
    int Attack,
    int CurrentLevel,
    int TotalLevels,
    string CurrentLocation,
    bool IsFinished,
    bool IsWon,
    DateTime LastPlayedAt,
    string Message);

public record GameSummaryDto(
    int Id,
    string PlayerName,
    int CurrentLevel,
    int Health,
    DateTime LastPlayedAt);

// Foutformaat van de API (ProblemDetails / ValidationProblemDetails).
public record ProblemDto(
    string? Title,
    string? Detail,
    int? Status,
    Dictionary<string, string[]>? Errors);
