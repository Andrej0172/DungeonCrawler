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

        ConsoleUi.Title("Dungeon Crawler");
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
                    await ShowInfoAsync(api);
                    break;
                case "4":
                    await ShowStatusAsync(api, quiet: false);
                    break;
                case "5":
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
        Console.WriteLine("3. Spelinformatie");
        Console.WriteLine("4. API-status");
        Console.WriteLine("5. Debug-oefening");
        Console.WriteLine("0. Afsluiten");
    }

    // Week 3/4: naam invoeren -> POST /api/game -> game wordt opgeslagen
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

        ShowGame(result.Value!);
        ConsoleUi.Info($"Onthoud je gamenummer: #{result.Value!.Id}");
    }

    // Week 4: kies een opgeslagen game -> GET /api/game/{id}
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
            ConsoleUi.Info("Er zijn nog geen opgeslagen games. Start eerst een nieuw spel.");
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

        ShowGame(result.Value!);
    }

    // Week 2: spelinformatie ophalen met GET /api/game/info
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
        Console.WriteLine($"Levels:          {info.TotalLevels}");
        Console.WriteLine($"Startgezondheid: {info.StartHealth}");
        Console.WriteLine($"Startaanval:     {info.StartAttack}");
        ConsoleUi.Info($"Versie {info.Version}");
    }

    // Week 1/2: status ophalen met GET /api/game/status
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
        Console.WriteLine($"Adres:     {api.BaseAddress}");
        Console.WriteLine($"Bericht:   {status.Message}");
        if (status.DatabaseOnline)
            ConsoleUi.Success("Database: online");
        else
            ConsoleUi.Error("Database: offline (staat MySQL/Wampserver aan?)");
        Console.WriteLine($"Servertijd: {status.ServerTime.ToLocalTime():HH:mm:ss}");
    }

    private static void ShowGame(GameDto game)
    {
        ConsoleUi.Header($"Game #{game.Id} - {game.PlayerName}");
        ConsoleUi.Success(game.Message);
        Console.WriteLine($"Locatie: {game.CurrentLocation}");
        Console.WriteLine($"Level:   {game.CurrentLevel}/{game.TotalLevels}");
        Console.Write("Leven:   ");
        ConsoleUi.WriteColor(ConsoleUi.HealthBar(game.Health, game.MaxHealth),
            ConsoleUi.HealthColor(game.Health, game.MaxHealth));
        Console.WriteLine($"Aanval:  {game.Attack}");
    }

    // Controle in de console (snelle feedback). De API controleert het daarna nogmaals:
    // de server vertrouwt nooit alleen op de client.
    private static string? AskPlayerName()
    {
        while (true)
        {
            var name = ConsoleUi.Ask("Wat is je naam? (Enter = terug) ");
            if (name == null) return null;
            if (name.Length == 0) return null;

            if (name.Length < 2 || name.Length > 20)
            {
                ConsoleUi.Error("De naam moet tussen de 2 en 20 tekens lang zijn.");
                continue;
            }

            return name;
        }
    }
}
