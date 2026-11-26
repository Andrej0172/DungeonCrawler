namespace RPG_Console.Oefeningen;

// Oefening 6 uit "Debuggen in C#".
// Starten: kies "3. Debug-oefening" in het menu van de console.
// Zet een breakpoint op de eerste regel van ApplyDamageOrigineel en start met F5.
public static class DebugOefening
{
    public static void Run()
    {
        Console.WriteLine("--- Opdracht A: originele (foute) methode ---");
        // Voorspelling: 10 - 15 = -5, dus verwacht 0. De methode geeft echter 100 terug.
        Console.WriteLine($"ApplyDamageOrigineel(10, 15) = {ApplyDamageOrigineel(10, 15)}");

        Console.WriteLine();
        Console.WriteLine("--- Opdracht B: verbeterde methode ---");
        Check("Schade groter dan gezondheid", ApplyDamage(10, 15), 0);
        Check("Schade gelijk aan 0", ApplyDamage(10, 0), 10);
        Check("Schade precies gelijk aan gezondheid", ApplyDamage(10, 10), 0);
    }

    // Origineel uit de opdracht. De fout zit in "health = 100;":
    // bij een negatieve gezondheid wordt de speler volledig genezen in plaats van op 0 gezet.
    static int ApplyDamageOrigineel(int health, int damage)
    {
        health -= damage;

        if (health < 0)
        {
            health = 100;
        }

        return health;
    }

    // Verbeterd: de gezondheid kan nooit onder nul komen.
    public static int ApplyDamage(int health, int damage)
    {
        health -= damage;

        if (health < 0)
        {
            health = 0;
        }

        return health;
    }

    static void Check(string situatie, int resultaat, int verwacht)
    {
        string uitkomst = resultaat == verwacht ? "OK" : "FOUT";
        Console.WriteLine($"[{uitkomst}] {situatie}: {resultaat} (verwacht {verwacht})");
    }
}
