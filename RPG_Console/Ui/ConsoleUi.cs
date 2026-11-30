namespace RPG_Console.Ui;

// Alles wat met weergave te maken heeft: kleuren, kopjes, levensbalk.
public static class ConsoleUi
{
    public static void Title(string text)
    {
        var line = new string('=', text.Length + 8);
        WriteColor(line, ConsoleColor.DarkYellow);
        WriteColor($"=== {text} ===", ConsoleColor.Yellow);
        WriteColor(line, ConsoleColor.DarkYellow);
    }

    public static void Header(string text) => WriteColor($"\n-- {text} --", ConsoleColor.Cyan);

    public static void Success(string text) => WriteColor(text, ConsoleColor.Green);

    public static void Error(string text) => WriteColor("! " + text, ConsoleColor.Red);

    public static void Info(string text) => WriteColor(text, ConsoleColor.Gray);

    public static void WriteColor(string text, ConsoleColor color)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = previous;
    }

    // Bijvoorbeeld: [##########----------] 50/100
    public static string HealthBar(int health, int max, int width = 20)
    {
        if (max <= 0) return "";
        var filled = (int)Math.Round((double)Math.Clamp(health, 0, max) / max * width);
        return $"[{new string('#', filled)}{new string('-', width - filled)}] {health}/{max}";
    }

    public static ConsoleColor HealthColor(int health, int max) =>
        (health * 100 / Math.Max(max, 1)) switch
        {
            > 60 => ConsoleColor.Green,
            > 30 => ConsoleColor.Yellow,
            _ => ConsoleColor.Red
        };

    // Vraagt invoer; geeft null terug als er geen invoer meer is (Ctrl+Z / Ctrl+D).
    public static string? Ask(string question)
    {
        Console.Write(question);
        return Console.ReadLine()?.Trim();
    }
}
