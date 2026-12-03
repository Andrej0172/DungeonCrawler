using Game.Domain;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Api.Services;

// Bewegen door de kerker en rusten.
public class MovementService
{
    private readonly GameDbContext _context;

    public MovementService(GameDbContext context)
    {
        _context = context;
    }

    // POST /api/game/{id}/move
    // Voorwaarden: game loopt nog, huidige ruimte is afgerond, er is nog een volgend level.
    public async Task<GameActionResult> MoveAsync(int gameId, CancellationToken ct = default)
    {
        var game = await _context.FindGameAsync(gameId, ct);
        if (game == null) return GameActionResult.Missing(gameId);

        if (game.IsFinished)
            return GameActionResult.Invalid("Deze game is al afgelopen.");
        if (!game.RoomCleared)
            return GameActionResult.Invalid("Je kunt nog niet verder: deze ruimte is nog niet afgerond.");
        if (game.CurrentLevel >= GameRules.TotalLevels)
            return GameActionResult.Invalid("Er is geen dieper level meer.");

        var level = await _context.FindLevelAsync(game.CurrentLevel + 1, ct);
        if (level == null)
            return GameActionResult.Invalid($"Level {game.CurrentLevel + 1} bestaat niet in de database.");

        var events = new List<string>();
        EnterRoom(game, level, events);

        game.Turns++;
        game.LastPlayedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        return GameActionResult.Ok(GameMapper.ToResponse(game, level, events));
    }

    // POST /api/game/{id}/rest
    // Voorwaarden: in een rustplaats, nog niet gerust, geen gevecht.
    public async Task<GameActionResult> RestAsync(int gameId, CancellationToken ct = default)
    {
        var game = await _context.FindGameAsync(gameId, ct);
        if (game == null) return GameActionResult.Missing(gameId);

        var level = await _context.FindLevelAsync(game.CurrentLevel, ct);

        if (game.IsFinished)
            return GameActionResult.Invalid("Deze game is al afgelopen.");
        if (level?.RoomType != RoomType.Rest)
            return GameActionResult.Invalid("Je kunt alleen rusten in een rustplaats.");
        if (game.HasRested)
            return GameActionResult.Invalid("Je hebt hier al gerust.");

        var player = game.Player;
        var heal = Math.Min(player.MaxHealth * GameRules.RestHealPercent / 100, player.MaxHealth - player.Health);
        player.Health += heal;
        game.HasRested = true;
        game.Turns++;
        game.LastPlayedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        var events = new List<string>
        {
            heal > 0
                ? $"Je rust uit en krijgt {heal} leven terug ({player.Health}/{player.MaxHealth})."
                : "Je rust even uit, maar je was al helemaal gezond."
        };
        return GameActionResult.Ok(GameMapper.ToResponse(game, level, events));
    }

    // Toestand aanpassen bij het binnenkomen van een nieuwe ruimte.
    private static void EnterRoom(GameEntity game, Level level, List<string> events)
    {
        var player = game.Player;

        game.CurrentLevel = level.Number;
        game.CurrentLocation = level.Name;
        game.HasRested = false;

        events.Add($"Je daalt af naar level {level.Number}: {level.Name}.");
        events.Add(level.Description);

        switch (level.RoomType)
        {
            case RoomType.Enemy:
            case RoomType.Boss:
                game.CurrentEnemyHealth = level.Enemy!.Health;
                game.RoomCleared = false;
                events.Add(level.RoomType == RoomType.Boss
                    ? $"De eindbaas {level.Enemy.Name} staat op! {level.Enemy.Description}"
                    : $"Een {level.Enemy.Name} valt je aan! {level.Enemy.Description}");
                break;

            case RoomType.Treasure:
            case RoomType.Rest:
                game.CurrentEnemyHealth = null;
                game.RoomCleared = true;
                if (level.RoomType == RoomType.Rest)
                    events.Add("Dit is een rustplaats. Je kunt hier één keer rusten.");
                break;
        }

        // Beloningen van de ruimte (schatkamer of bron)
        if (level.RewardGold > 0)
        {
            player.Gold += level.RewardGold;
            events.Add($"Je vindt {level.RewardGold} goud.");
        }
        if (level.RewardPotions > 0)
        {
            player.Potions += level.RewardPotions;
            events.Add($"Je vindt {level.RewardPotions} drankje(s).");
        }
        if (level.RewardAttack > 0)
        {
            player.Attack += level.RewardAttack;
            events.Add($"Je vindt een beter wapen: aanval +{level.RewardAttack} (nu {player.Attack}).");
        }
    }
}
