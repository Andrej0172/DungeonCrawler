using RPG_Console.Models;
using RPG_Console.Services;
using RPG_Console.Ui;

namespace RPG_Console;

public static class Program
{
    // Standaardadres van de API (zelfde poort als launchSettings.json en .vscode/launch.json).
    // Andere poort? Zet de omgevingsvariabele DUNGEON_API_URL, bijv. http://localhost:5167
    private const string DefaultApiUrl = "http://localhost:5265";

    public static async Task Main(string[] args)
    {
        // Eén HttpClient voor de hele applicatie (niet per request een nieuwe maken).
        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("DUNGEON_API_URL") ?? DefaultApiUrl),
            Timeout = TimeSpan.FromSeconds(5)
        };
        var api = new GameApiClient(httpClient);

        ConsoleUi.Title("De Vergeten Kerker");
        await ShowStatusAsync(api, quiet: true);

        bool running = true;
        while (running)
        {
            ShowMenu();
            var choice = ConsoleUi.Ask("Maak een keuze: ");
            if (choice == null)
            {
                break; // geen invoer meer: netjes stoppen
            }

            switch (choice)
            {
                case "1":
                    await StartNewGameAsync(api);
                    break;
                case "2":
                    await ResumeGameAsync(api);
                    break;
                case "3":
                    await ShowHighscoresAsync(api);
                    break;
                case "4":
                    await ShowInfoAsync(api);
                    break;
                case "5":
                    await ShowStatusAsync(api, quiet: false);
                    break;
                case "6":
                    Oefeningen.DebugOefening.Run();
                    break;
                case "0":
                    running = false;
                    ConsoleUi.Success("Tot de volgende keer, avonturier!");
                    break;
                default:
                    ConsoleUi.Error($"Onbekende keuze \"{choice}\". Kies een nummer uit het menu.");
                    break;
            }
        }
    }

    private static void ShowMenu()
    {
        ConsoleUi.Header("Hoofdmenu");
        Console.WriteLine("1. Nieuw spel");
        Console.WriteLine("2. Game hervatten");
        Console.WriteLine("3. Highscores");
        Console.WriteLine("4. Spelinformatie en regels");
        Console.WriteLine("5. API-status");
        Console.WriteLine("6. Debug-oefening");
        Console.WriteLine("0. Afsluiten");
    }

    // ===================== SPELEN =====================

    // De game-loop: toestand tonen -> keuze vragen -> actie naar de API -> resultaat tonen.
    // De API bepaalt welke acties mogen (AvailableActions); de console laat alleen die zien.
    private static async Task PlayAsync(GameApiClient api, GameDto game)
    {
        GameScreen.ShowEvents(game.Events);

        while (true)
        {
            GameScreen.ShowStatus(game);

            if (game.IsFinished)
            {
                GameScreen.ShowEnd(game);
                return;
            }

            // Keuzes nummeren: 1..n = acties uit de API, 0 = terug naar menu
            Console.WriteLine();
            for (int i = 0; i < game.AvailableActions.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {GameScreen.ActionLabel(game.AvailableActions[i])}");
            }
            Console.WriteLine("0. Opslaan en terug naar het hoofdmenu");

            var input = ConsoleUi.Ask("Wat doe je? ");
            if (input == null || input == "0")
            {
                ConsoleUi.Info($"Game #{game.Id} is opgeslagen. Hervat hem later via het hoofdmenu.");
                return;
            }

            if (!int.TryParse(input, out var number) || number < 1 || number > game.AvailableActions.Count)
            {
                ConsoleUi.Error("Kies een van de nummers hierboven.");
                continue;
            }

            var action = game.AvailableActions[number - 1];
            var result = await api.DoActionAsync(game.Id, action);
            if (!result.Success)
            {
                ConsoleUi.Error(result.Error!);
                if (result.Error!.Contains("niet bereikbaar")) return;
                continue;
            }

            game = result.Value!;
            Console.WriteLine();
            GameScreen.ShowEvents(game.Events);
        }
    }

    // ===================== MENU-OPTIES =====================

    // Naam invoeren -> POST /api/game -> game wordt opgeslagen -> meteen spelen
    private static async Task StartNewGameAsync(GameApiClient api)
    {
        ConsoleUi.Header("Nieuw spel");
        var playerName = AskPlayerName();
        if (playerName == null) return;

        var result = await api.StartGameAsync(playerName);
        if (!result.Success)
        {
            ConsoleUi.Error(result.Error!);
            return;
        }

        ConsoleUi.Success(result.Value!.Message);
        await PlayAsync(api, result.Value!);
    }

    // Kies een opgeslagen game -> GET /api/game/{id} -> verder spelen
    private static async Task ResumeGameAsync(GameApiClient api)
    {
        ConsoleUi.Header("Game hervatten");

        var saved = await api.GetSavedGamesAsync();
        if (!saved.Success)
        {
            ConsoleUi.Error(saved.Error!);
            return;
        }

        if (saved.Value!.Count == 0)
        {
            ConsoleUi.Info("Er zijn geen lopende games. Start eerst een nieuw spel.");
            return;
        }

        Console.WriteLine($"{"Nr",-6}{"Speler",-22}{"Level",-8}{"HP",-6}Laatst gespeeld");
        foreach (var g in saved.Value)
        {
            Console.WriteLine($"#{g.Id,-5}{g.PlayerName,-22}{g.CurrentLevel,-8}{g.Health,-6}{g.LastPlayedAt.ToLocalTime():dd-MM HH:mm}");
        }

        var input = ConsoleUi.Ask("Gamenummer (Enter = terug): ");
        if (string.IsNullOrEmpty(input)) return;

        if (!int.TryParse(input.TrimStart('#'), out var id) || id <= 0)
        {
            ConsoleUi.Error("Voer een geldig gamenummer in.");
            return;
        }

        var result = await api.GetGameAsync(id);
        if (!result.Success)
        {
            ConsoleUi.Error(result.Error!);
            return;
        }

        ConsoleUi.Success(result.Value!.Message);
        await PlayAsync(api, result.Value!);
    }

    private static async Task ShowHighscoresAsync(GameApiClient api)
    {
        var result = await api.GetHighscoresAsync();
        if (!result.Success)
        {
            ConsoleUi.Error(result.Error!);
            return;
        }

        ConsoleUi.Header("Highscores");
        if (result.Value!.Count == 0)
        {
            ConsoleUi.Info("Nog geen afgeronde games. Jij kunt de eerste zijn!");
            return;
        }

        Console.WriteLine($"{"#",-4}{"Speler",-22}{"Uitslag",-12}{"Level",-7}{"Goud",-7}{"Beurten",-9}Score");
        foreach (var h in result.Value)
        {
            var line = $"{h.Rank,-4}{h.PlayerName,-22}{(h.IsWon ? "Gewonnen" : "Verloren"),-12}{h.Level,-7}{h.Gold,-7}{h.Turns,-9}{h.Score}";
            ConsoleUi.WriteColor(line, h.IsWon ? ConsoleColor.Green : ConsoleColor.Gray);
        }
    }

    // Spelinformatie ophalen met GET /api/game/info
    private static async Task ShowInfoAsync(GameApiClient api)
    {
        var result = await api.GetInfoAsync();
        if (!result.Success)
        {
            ConsoleUi.Error(result.Error!);
            return;
        }

        var info = result.Value!;
        ConsoleUi.Header(info.Title);
        Console.WriteLine(info.Description);
        Console.WriteLine($"Levels: {info.TotalLevels}   Startleven: {info.StartHealth}   Startaanval: {info.StartAttack}");
        if (info.Rules is { Count: > 0 })
        {
            Console.WriteLine("Regels:");
            foreach (var rule in info.Rules)
            {
                Console.WriteLine($"  - {rule}");
            }
        }
        ConsoleUi.Info($"Versie {info.Version}");
    }

    // Status ophalen met GET /api/game/status
    private static async Task ShowStatusAsync(GameApiClient api, bool quiet)
    {
        var result = await api.GetStatusAsync();
        if (!result.Success)
        {
            ConsoleUi.Error($"{result.Error} ({api.BaseAddress})");
            return;
        }

        var status = result.Value!;
        if (quiet && status.DatabaseOnline)
        {
            ConsoleUi.Success($"Verbonden met de API ({api.BaseAddress})");
            return;
        }

        ConsoleUi.Header("API-status");
        Console.WriteLine($"Adres:      {api.BaseAddress}");
        Console.WriteLine($"Bericht:    {status.Message}");
        if (status.DatabaseOnline)
            ConsoleUi.Success("Database:   online");
        else
            ConsoleUi.Error("Database:   offline (staat MySQL/Wampserver aan?)");
        Console.WriteLine($"Servertijd: {status.ServerTime.ToLocalTime():HH:mm:ss}");
    }

    // Controle in de console (snelle feedback). De API controleert het daarna nogmaals:
    // de server vertrouwt nooit alleen op de client.
    private static string? AskPlayerName()
    {
        while (true)
        {
            var name = ConsoleUi.Ask("Wat is je naam? (Enter = terug) ");
            if (string.IsNullOrEmpty(name)) return null;

            if (name.Length < 2 || name.Length > 20)
            {
                ConsoleUi.Error("De naam moet tussen de 2 en 20 tekens lang zijn.");
                continue;
            }

            return name;
        }
    }
}
