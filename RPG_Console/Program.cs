namespace RPG_Console;

public static class Program
{
    public static void Main(string[] args)
    {
        bool running = true;

        while (running)
        {
            ShowMenu();
            string? input = Console.ReadLine();
            if (input == null)
            {
                // Geen invoer meer (bijv. Ctrl+Z / Ctrl+D): netjes stoppen.
                break;
            }

            string choice = input.Trim();

            switch (choice)
            {
                case "1":
                    StartNewGame();
                    break;
                case "2":
                    running = false;
                    Console.WriteLine("Tot de volgende keer, avonturier!");
                    break;
                case "3":
                    Oefeningen.DebugOefening.Run();
                    break;
                default:
                    Console.WriteLine($"Onbekende keuze \"{choice}\". Kies 1, 2 of 3.");
                    break;
            }

            Console.WriteLine();
        }
    }

    private static void ShowMenu()
    {
        Console.WriteLine("=== Dungeon Crawler ===");
        Console.WriteLine("1. Nieuw spel");
        Console.WriteLine("2. Afsluiten");
        Console.WriteLine("3. Debug-oefening");
        Console.Write("Maak een keuze: ");
    }

    private static void StartNewGame()
    {
        string name = AskPlayerName();
        Console.WriteLine();
        Console.WriteLine($"Welkom, {name}! De poort van de kerker kraakt open...");
        Console.WriteLine("Je avontuur begint binnenkort.");
    }

    private static string AskPlayerName()
    {
        while (true)
        {
            Console.Write("Wat is je naam? ");
            string? input = Console.ReadLine();
            if (input == null)
            {
                return "Onbekende avonturier";
            }

            string name = input.Trim();

            if (name.Length > 0)
            {
                return name;
            }

            Console.WriteLine("Je naam mag niet leeg zijn. Probeer het opnieuw.");
        }
    }
}
