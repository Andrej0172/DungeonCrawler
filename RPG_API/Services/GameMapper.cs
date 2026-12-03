using Game.Api.Models;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Api.Services;

// Zet entities om naar de GameResponse-DTO en bepaalt welke acties
// de speler op dit moment mag kiezen.
public static class GameMapper
{
    public static GameResponse ToResponse(GameEntity game, Level? level, IEnumerable<string>? events = null, string message = "")
    {
        var player = game.Player;
        var inFight = game.CurrentEnemyHealth is > 0 && level?.Enemy != null;

        return new GameResponse
        {
            Id = game.Id,
            PlayerName = player.Name,
            Health = player.Health,
            MaxHealth = player.MaxHealth,
            Attack = player.Attack,
            Defense = player.Defense,
            Gold = player.Gold,
            Potions = player.Potions,
            IsRaging = GameRules.IsRaging(player.Health, player.MaxHealth),

            CurrentLevel = game.CurrentLevel,
            TotalLevels = GameRules.TotalLevels,
            CurrentLocation = game.CurrentLocation,
            Room = level == null ? null : new RoomResponse
            {
                Number = level.Number,
                Name = level.Name,
                Description = level.Description,
                Type = level.RoomType.ToString(),
                Cleared = game.RoomCleared
            },
            Enemy = inFight ? new EnemyResponse
            {
                Name = level!.Enemy!.Name,
                Description = level.Enemy.Description,
                Health = game.CurrentEnemyHealth!.Value,
                MaxHealth = level.Enemy.Health,
                Attack = level.Enemy.Attack,
                Defense = level.Enemy.Defense
            } : null,
            Turns = game.Turns,
            EnemiesDefeated = game.EnemiesDefeated,
            IsFinished = game.IsFinished,
            IsWon = game.IsWon,
            LastPlayedAt = game.LastPlayedAt,

            AvailableActions = GetAvailableActions(game, level, inFight),
            Events = events?.ToList() ?? new List<string>(),
            Message = message
        };
    }

    // De API bepaalt welke acties mogen; de console toont alleen deze keuzes.
    public static List<string> GetAvailableActions(GameEntity game, Level? level, bool inFight)
    {
        var actions = new List<string>();
        if (game.IsFinished)
        {
            return actions;
        }

        var player = game.Player;

        if (inFight)
        {
            actions.Add("attack");
            if (player.Potions > 0) actions.Add("potion");
            return actions;
        }

        if (game.RoomCleared && game.CurrentLevel < GameRules.TotalLevels) actions.Add("move");
        if (level?.RoomType == RoomType.Rest && !game.HasRested) actions.Add("rest");
        if (player.Potions > 0 && player.Health < player.MaxHealth) actions.Add("potion");

        return actions;
    }
}
