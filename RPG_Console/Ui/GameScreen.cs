using RPG_Console.Models;

namespace RPG_Console.Ui;

// Tekent het speelscherm: waar ben je, hoe sta je ervoor, wat gebeurde er
// en wat kun je nu doen.
public static class GameScreen
{
    // Vertaling van de actienamen uit de API naar tekst voor de speler.
    public static string ActionLabel(string action) => action switch
    {
        "move" => "Verder naar het volgende level",
        "attack" => "Aanvallen",
        "potion" => "Drankje drinken",
        "rest" => "Rusten",
        _ => action
    };

    public static void ShowEvents(IEnumerable<string> events)
    {
        foreach (var e in events)
        {
            var color =
                e.Contains("GEWONNEN") ? ConsoleColor.Green :
                e.Contains("GAME OVER") ? ConsoleColor.Red :
                e.Contains("WOEDE") ? ConsoleColor.Magenta :
                e.Contains("voltreffer", StringComparison.OrdinalIgnoreCase) ? ConsoleColor.Yellow :
                e.Contains("slaat terug") ? ConsoleColor.DarkRed :
                e.Contains("verslagen!") || e.Contains("Je vindt") || e.Contains("sterker") ? ConsoleColor.Green :
                ConsoleColor.White;
            ConsoleUi.WriteColor("  > " + e, color);
        }
    }

    public static void ShowStatus(GameDto game)
    {
        Console.WriteLine();
        var levelText = game.CurrentLevel == 0 ? "Ingang" : $"Level {game.CurrentLevel}/{game.TotalLevels}";
        ConsoleUi.WriteColor($"[{levelText}] {game.CurrentLocation}", ConsoleColor.Cyan);

        if (game.Room != null && game.Enemy == null && !game.IsFinished)
        {
            ConsoleUi.Info($"  {RoomTypeText(game.Room.Type)}");
        }

        // Speler
        Console.Write($"  {game.PlayerName,-14}");
        ConsoleUi.WriteColor(ConsoleUi.HealthBar(game.Health, game.MaxHealth),
            ConsoleUi.HealthColor(game.Health, game.MaxHealth));
        Console.Write($"  Aanval {game.Attack}  Verdediging {game.Defense}  Goud {game.Gold}  Drankjes {game.Potions}");
        if (game.IsRaging)
        {
            ConsoleUi.WriteColor("  [WOEDE]", ConsoleColor.Magenta);
        }
        else
        {
            Console.WriteLine();
        }

        // Vijand
        if (game.Enemy != null)
        {
            var enemyName = char.ToUpper(game.Enemy.Name[0]) + game.Enemy.Name[1..];
            Console.Write($"  {enemyName,-14}");
            ConsoleUi.WriteColor(ConsoleUi.HealthBar(game.Enemy.Health, game.Enemy.MaxHealth), ConsoleColor.Red);
            ConsoleUi.Info($"  Aanval {game.Enemy.Attack}  Verdediging {game.Enemy.Defense}");
        }
    }

    public static void ShowEnd(GameDto game)
    {
        Console.WriteLine();
        if (game.IsWon)
        {
            ConsoleUi.Title("GEWONNEN!");
        }
        else
        {
            ConsoleUi.WriteColor("=== GAME OVER ===", ConsoleColor.Red);
        }
        Console.WriteLine($"Level {game.CurrentLevel}, {game.EnemiesDefeated} vijanden verslagen, {game.Gold} goud, {game.Turns} beurten.");
        ConsoleUi.Info("Bekijk de highscores in het hoofdmenu.");
    }

    private static string RoomTypeText(string type) => type switch
    {
        "Treasure" => "Een schatkamer.",
        "Rest" => "Een rustplaats.",
        "Enemy" or "Boss" => "De ruimte is veilig.",
        _ => ""
    };
}
