using Microsoft.EntityFrameworkCore;
using Game.Api.Exceptions;
using Game.Api.Models;
using Game.Domain;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Api.Services;

// De service bevat de spelregels. De controller regelt alleen HTTP.
public class GameService
{
    // Spelregels/instellingen op één plek, zodat ze makkelijk aan te passen zijn.
    public const int TotalLevels = 10;
    public const int StartHealth = 100;
    public const int StartAttack = 10;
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
                        + "Overleef je tot de bodem van de kerker?",
            TotalLevels = TotalLevels,
            StartHealth = StartHealth,
            StartAttack = StartAttack,
            Version = "0.4 (week 4)"
        };
    }

    // Extra: status met een echte databasecontrole.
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

    // Week 3 + 4: nieuwe game starten en opslaan.
    // 1. request ontvangen  2. voorwaarden controleren  3. toestand maken
    // 4. opslaan  5. response maken
    public async Task<GameResponse> StartAsync(StartGameRequest request, CancellationToken ct = default)
    {
        // Voorwaarde: [ApiController] valideert de DTO al, maar de service
        // vertrouwt daar niet blind op (de service kan ook van elders aangeroepen worden).
        var name = request.PlayerName?.Trim() ?? "";
        if (name.Length < 2)
        {
            throw new GameRuleException("Een spelernaam moet minstens 2 tekens hebben.");
        }

        var now = DateTime.UtcNow;

        var player = new Player
        {
            Name = name,
            Health = StartHealth,
            MaxHealth = StartHealth,
            Attack = StartAttack
        };

        var game = new GameEntity
        {
            Player = player,              // EF Core vult PlayerId zelf in bij het opslaan
            CurrentLevel = 1,
            CurrentLocation = StartLocation,
            CreatedAt = now,
            LastPlayedAt = now
        };

        _context.Games.Add(game);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Nieuwe game {GameId} gestart voor speler {PlayerName}", game.Id, name);

        return ToResponse(game, $"Welkom, {name}! Je staat bij de {StartLocation.ToLower()}. "
                                + $"Game #{game.Id} is opgeslagen.");
    }

    // Week 4: game ophalen (hervatten).
    // Geeft null terug als de game niet bestaat; de controller maakt daar een 404 van.
    // (Bewust geen exception: "niet gevonden" is een normale situatie, geen fout,
    //  en zo pauzeert de debugger niet bij elke onbekende id.)
    public async Task<GameResponse?> GetAsync(int gameId, CancellationToken ct = default)
    {
        var game = await _context.Games
            .Include(g => g.Player)
            .SingleOrDefaultAsync(g => g.Id == gameId, ct);

        if (game == null)
        {
            return null;
        }

        // Hervatten telt als "gespeeld": tijdstip bijwerken.
        game.LastPlayedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        var message = game.IsFinished
            ? (game.IsWon ? "Deze game is al gewonnen." : "Deze game is al verloren.")
            : $"Welkom terug, {game.Player.Name}! Je bent in level {game.CurrentLevel}.";

        return ToResponse(game, message);
    }

    // Extra: lijst van opgeslagen (niet afgeronde) games, nieuwste eerst.
    public async Task<List<GameSummaryResponse>> GetSavedAsync(CancellationToken ct = default)
    {
        return await _context.Games
            .AsNoTracking()                       // alleen lezen: geen change tracking nodig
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

    // Entity -> DTO. Zo blijft de databasestructuur verborgen voor de console.
    private static GameResponse ToResponse(GameEntity game, string message) => new()
    {
        Id = game.Id,
        PlayerName = game.Player.Name,
        Health = game.Player.Health,
        MaxHealth = game.Player.MaxHealth,
        Attack = game.Player.Attack,
        CurrentLevel = game.CurrentLevel,
        TotalLevels = TotalLevels,
        CurrentLocation = game.CurrentLocation,
        IsFinished = game.IsFinished,
        IsWon = game.IsWon,
        LastPlayedAt = game.LastPlayedAt,
        Message = message
    };
}
