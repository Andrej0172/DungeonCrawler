using Game.Domain;
using Game.Domain.Entities;
using GameEntity = Game.Domain.Entities.Game;

namespace Game.Api.Services;

// Gevechten en drankjes.
public class CombatService
{
    private readonly GameDbContext _context;
    private readonly Random _random;
    private readonly ILogger<CombatService> _logger;

    // Random wordt via dependency injection meegegeven. Zo zou je in een test
    // een Random met een vaste seed kunnen gebruiken (altijd dezelfde uitkomst).
    public CombatService(GameDbContext context, Random random, ILogger<CombatService> logger)
    {
        _context = context;
        _random = random;
        _logger = logger;
    }

    // POST /api/game/{id}/attack
    // 1. request ontvangen  2. voorwaarden controleren  3. toestand aanpassen
    // 4. opslaan            5. response maken
    public async Task<GameActionResult> AttackAsync(int gameId, CancellationToken ct = default)
    {
        // 1. Game en level laden
        var game = await _context.FindGameAsync(gameId, ct);
        if (game == null) return GameActionResult.Missing(gameId);

        var level = await _context.FindLevelAsync(game.CurrentLevel, ct);
        var enemy = level?.Enemy;

        // 2. Voorwaarden
        if (game.IsFinished)
            return GameActionResult.Invalid("Deze game is al afgelopen.");
        if (enemy == null || game.CurrentEnemyHealth is not > 0)
            return GameActionResult.Invalid("Er is hier niemand om aan te vallen.");

        // 3. Toestand aanpassen
        var player = game.Player;
        var events = new List<string>();

        // 3a. Speler valt aan (eigen spelregel Woede zit in EffectiveAttack)
        var raging = GameRules.IsRaging(player.Health, player.MaxHealth);
        var attack = GameRules.EffectiveAttack(player.Attack, player.Health, player.MaxHealth);
        var damage = GameRules.CalculateDamage(attack, enemy.Defense, _random, out var critical);

        game.CurrentEnemyHealth -= damage;
        events.Add((raging ? "WOEDE! " : "") + (critical ? "Voltreffer! " : "")
                   + $"Je raakt de {enemy.Name} voor {damage} schade.");

        if (game.CurrentEnemyHealth <= 0)
        {
            // 3b. Vijand verslagen
            DefeatEnemy(game, level!, enemy, events);
        }
        else
        {
            events.Add($"De {enemy.Name} heeft nog {game.CurrentEnemyHealth}/{enemy.Health} leven.");
            // 3c. Tegenaanval
            EnemyAttacks(game, enemy, events);
        }

        game.Turns++;
        game.LastPlayedAt = DateTime.UtcNow;

        // 4. Opslaan
        await _context.SaveChangesAsync(ct);

        // 5. Response maken
        return GameActionResult.Ok(GameMapper.ToResponse(game, level, events));
    }

    // POST /api/game/{id}/potion
    // Kan altijd (als je een drankje hebt en niet vol leven), maar in een gevecht
    // kost het een beurt: de vijand valt dan aan.
    public async Task<GameActionResult> UsePotionAsync(int gameId, CancellationToken ct = default)
    {
        var game = await _context.FindGameAsync(gameId, ct);
        if (game == null) return GameActionResult.Missing(gameId);

        var level = await _context.FindLevelAsync(game.CurrentLevel, ct);
        var player = game.Player;

        if (game.IsFinished)
            return GameActionResult.Invalid("Deze game is al afgelopen.");
        if (player.Potions <= 0)
            return GameActionResult.Invalid("Je hebt geen drankjes meer.");
        if (player.Health >= player.MaxHealth)
            return GameActionResult.Invalid("Je leven is al vol.");

        var heal = Math.Min(GameRules.PotionHeal, player.MaxHealth - player.Health);
        player.Health += heal;
        player.Potions--;

        var events = new List<string>
        {
            $"Je drinkt een drankje: +{heal} leven ({player.Health}/{player.MaxHealth}). Nog {player.Potions} over."
        };

        var inFight = level?.Enemy != null && game.CurrentEnemyHealth is > 0;
        if (inFight)
        {
            EnemyAttacks(game, level!.Enemy!, events);
        }

        game.Turns++;
        game.LastPlayedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);

        return GameActionResult.Ok(GameMapper.ToResponse(game, level, events));
    }

    private void EnemyAttacks(GameEntity game, Enemy enemy, List<string> events)
    {
        var player = game.Player;
        var wasRaging = GameRules.IsRaging(player.Health, player.MaxHealth);
        var damage = GameRules.CalculateDamage(enemy.Attack, player.Defense, _random, out var critical);

        player.Health = Math.Max(0, player.Health - damage);
        events.Add((critical ? "Au, voltreffer! " : "")
                   + $"De {enemy.Name} slaat terug: {damage} schade. Je hebt nog {player.Health}/{player.MaxHealth} leven.");

        if (player.Health == 0)
        {
            game.IsFinished = true;
            game.IsWon = false;
            game.CurrentEnemyHealth = null;
            events.Add($"Je bent verslagen door de {enemy.Name}. GAME OVER.");
            _logger.LogInformation("Game {GameId} verloren in level {Level}", game.Id, game.CurrentLevel);
        }
        else if (!wasRaging && GameRules.IsRaging(player.Health, player.MaxHealth))
        {
            events.Add("Je bloed kookt... je WOEDE ontwaakt! Zolang je leven laag is, doe je meer schade.");
        }
    }

    private void DefeatEnemy(GameEntity game, Level level, Enemy enemy, List<string> events)
    {
        var player = game.Player;

        game.CurrentEnemyHealth = null;
        game.RoomCleared = true;
        game.EnemiesDefeated++;

        player.Gold += enemy.GoldReward;
        player.Attack += GameRules.LevelUpAttack;
        player.MaxHealth += GameRules.LevelUpMaxHealth;
        player.Health += GameRules.LevelUpMaxHealth;

        events.Add($"De {enemy.Name} is verslagen! Je krijgt {enemy.GoldReward} goud.");
        events.Add($"Je wordt sterker: aanval {player.Attack}, maximaal leven {player.MaxHealth}.");

        if (level.RoomType == RoomType.Boss)
        {
            game.IsFinished = true;
            game.IsWon = true;
            events.Add("Je hebt de Vergeten Kerker overwonnen. GEWONNEN!");
            _logger.LogInformation("Game {GameId} gewonnen in {Turns} beurten", game.Id, game.Turns + 1);
        }
    }
}
