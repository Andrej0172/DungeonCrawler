using Microsoft.EntityFrameworkCore;
using Game.Api.Exceptions;
using Game.Api.Models;
using Game.Domain;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Api.Services;

// Starten, ophalen en overzichten. Bewegen zit in MovementService,
// vechten en drankjes in CombatService.
public class GameService
{
    private const string StartLocation = "Ingang van de kerker";

    private readonly GameDbContext _context;
    private readonly ILogger<GameService> _logger;

    public GameService(GameDbContext context, ILogger<GameService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Week 2: spelinformatie. Staat bewust in de service en niet in de controller.
    public GameInfoResponse GetInfo()
    {
        return new GameInfoResponse
        {
            Title = "De Vergeten Kerker",
            Description = "Daal af door tien levels vol monsters, schatten en rustplaatsen. "
                        + "Versla de Kerkerkoning in level 10 om te winnen.",
            TotalLevels = GameRules.TotalLevels,
            StartHealth = GameRules.StartHealth,
            StartAttack = GameRules.StartAttack,
            Version = "0.5",
            Rules = new List<string>
            {
                "Je kunt pas naar het volgende level als de ruimte is afgerond.",
                "In een gevecht slaat de vijand na elke aanval terug.",
                $"Schade = aanval - verdediging, met {GameRules.CritChancePercent}% kans op een voltreffer (dubbele schade).",
                $"Na elke verslagen vijand: +{GameRules.LevelUpAttack} aanval en +{GameRules.LevelUpMaxHealth} maximaal leven.",
                $"Een drankje geeft {GameRules.PotionHeal} leven terug. In een gevecht kost het een beurt.",
                $"In een rustplaats kun je één keer rusten: +{GameRules.RestHealPercent}% van je maximale leven.",
                $"Woede: onder {GameRules.RageThresholdPercent}% leven doe je {(GameRules.RageMultiplier - 1) * 100:0}% meer schade.",
                "Leven op 0 = verloren. De Kerkerkoning verslaan = gewonnen."
            }
        };
    }

    public async Task<bool> IsDatabaseOnlineAsync(CancellationToken ct = default)
    {
        try
        {
            return await _context.Database.CanConnectAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Databasecontrole mislukt");
            return false;
        }
    }

    // Nieuwe game starten en opslaan.
    // 1. request ontvangen  2. voorwaarden controleren  3. toestand maken
    // 4. opslaan  5. response maken
    public async Task<GameResponse> StartAsync(StartGameRequest request, CancellationToken ct = default)
    {
        var name = request.PlayerName?.Trim() ?? "";
        if (name.Length < 2)
        {
            throw new GameRuleException("Een spelernaam moet minstens 2 tekens hebben.");
        }

        var now = DateTime.UtcNow;

        var player = new Player
        {
            Name = name,
            Health = GameRules.StartHealth,
            MaxHealth = GameRules.StartHealth,
            Attack = GameRules.StartAttack,
            Defense = GameRules.StartDefense,
            Potions = GameRules.StartPotions
        };

        var game = new GameEntity
        {
            Player = player,
            CurrentLevel = 0,                 // je begint bij de ingang
            CurrentLocation = StartLocation,
            RoomCleared = true,               // bij de ingang mag je meteen verder
            CreatedAt = now,
            LastPlayedAt = now
        };

        _context.Games.Add(game);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Nieuwe game {GameId} gestart voor speler {PlayerName}", game.Id, name);

        return GameMapper.ToResponse(game, level: null,
            events: new[] { $"{name} staat bij de ingang van de Vergeten Kerker. Een trap leidt naar beneden." },
            message: $"Game #{game.Id} is opgeslagen.");
    }

    // Game ophalen (hervatten). null = bestaat niet; de controller maakt daar 404 van.
    public async Task<GameResponse?> GetAsync(int gameId, CancellationToken ct = default)
    {
        var game = await _context.FindGameAsync(gameId, ct);
        if (game == null)
        {
            return null;
        }

        var level = await _context.FindLevelAsync(game.CurrentLevel, ct);

        game.LastPlayedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        var message = game.IsFinished
            ? (game.IsWon ? "Deze game is al gewonnen!" : "Deze game is al verloren.")
            : $"Welkom terug, {game.Player.Name}!";

        return GameMapper.ToResponse(game, level, message: message);
    }

    // Lijst van opgeslagen (niet afgeronde) games, nieuwste eerst.
    public async Task<List<GameSummaryResponse>> GetSavedAsync(CancellationToken ct = default)
    {
        return await _context.Games
            .AsNoTracking()
            .Where(g => !g.IsFinished)
            .OrderByDescending(g => g.LastPlayedAt)
            .Take(10)
            .Select(g => new GameSummaryResponse
            {
                Id = g.Id,
                PlayerName = g.Player.Name,
                CurrentLevel = g.CurrentLevel,
                Health = g.Player.Health,
                LastPlayedAt = g.LastPlayedAt
            })
            .ToListAsync(ct);
    }

    // Top 10 van afgeronde games. De score wordt in C# berekend (GameRules.CalculateScore).
    public async Task<List<HighscoreResponse>> GetHighscoresAsync(CancellationToken ct = default)
    {
        var finished = await _context.Games
            .AsNoTracking()
            .Where(g => g.IsFinished)
            .Select(g => new
            {
                g.Id,
                g.Player.Name,
                g.IsWon,
                g.CurrentLevel,
                g.Player.Gold,
                g.Player.Health,
                g.EnemiesDefeated,
                g.Turns
            })
            .ToListAsync(ct);

        return finished
            .Select(g => new HighscoreResponse
            {
                GameId = g.Id,
                PlayerName = g.Name,
                IsWon = g.IsWon,
                Level = g.CurrentLevel,
                Gold = g.Gold,
                EnemiesDefeated = g.EnemiesDefeated,
                Turns = g.Turns,
                Score = GameRules.CalculateScore(g.IsWon, g.CurrentLevel, g.Gold, g.EnemiesDefeated, g.Health, g.Turns)
            })
            .OrderByDescending(h => h.Score)
            .Take(10)
            .Select((h, index) => { h.Rank = index + 1; return h; })
            .ToList();
    }
}
