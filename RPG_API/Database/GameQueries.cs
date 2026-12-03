using Microsoft.EntityFrameworkCore;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Domain;

// Veelgebruikte queries, zodat elke service dezelfde manier van laden gebruikt.
public static class GameQueries
{
    // Game + speler in één query.
    public static Task<GameEntity?> FindGameAsync(this GameDbContext context, int gameId, CancellationToken ct = default) =>
        context.Games
            .Include(g => g.Player)
            .SingleOrDefaultAsync(g => g.Id == gameId, ct);

    // Level + (eventuele) vijand in één query. Level 0 (ingang) bestaat niet -> null.
    public static Task<Level?> FindLevelAsync(this GameDbContext context, int number, CancellationToken ct = default) =>
        context.Levels
            .Include(l => l.Enemy)
            .SingleOrDefaultAsync(l => l.Number == number, ct);
}
