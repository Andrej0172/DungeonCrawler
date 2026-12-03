namespace Game.Api.Services;

// Alle spelregels en getallen op één plek. Wil je het spel makkelijker of moeilijker
// maken, dan pas je alleen deze class aan.
public static class GameRules
{
    public const int TotalLevels = 10;

    // Startwaarden van een nieuwe speler
    public const int StartHealth = 100;
    public const int StartAttack = 10;
    public const int StartDefense = 2;
    public const int StartPotions = 2;

    // Drankje en rustplaats
    public const int PotionHeal = 40;
    public const int RestHealPercent = 50;

    // Gevecht
    public const int CritChancePercent = 15;   // kans op een voltreffer (dubbele schade)
    public const int DamageVariance = 2;       // schade varieert met -2 t/m +2

    // Na elke verslagen vijand word je sterker
    public const int LevelUpAttack = 1;
    public const int LevelUpMaxHealth = 5;

    // ===== EIGEN SPELREGEL: Woede =====
    // Voorwaarde: je leven is LAGER dan 30% van je maximale leven.
    // Effect:     je aanval is 50% sterker (afgerond).
    // Doel:       een bijna verloren gevecht kan nog spannend omslaan.
    public const int RageThresholdPercent = 30;
    public const double RageMultiplier = 1.5;

    public static bool IsRaging(int health, int maxHealth) =>
        health > 0 && health * 100 < maxHealth * RageThresholdPercent;

    public static int EffectiveAttack(int attack, int health, int maxHealth) =>
        IsRaging(health, maxHealth)
            ? (int)Math.Round(attack * RageMultiplier)
            : attack;

    // Schade = aanval - verdediging (minstens 1), met een kleine willekeurige afwijking.
    // Bij een voltreffer is de schade dubbel.
    public static int CalculateDamage(int attack, int defense, Random random, out bool critical)
    {
        var damage = Math.Max(1, attack - defense)
                   + random.Next(-DamageVariance, DamageVariance + 1);
        damage = Math.Max(1, damage);

        critical = random.Next(100) < CritChancePercent;
        return critical ? damage * 2 : damage;
    }

    // Score voor de highscorelijst.
    public static int CalculateScore(bool isWon, int level, int gold, int enemiesDefeated, int health, int turns) =>
        (isWon ? 1000 : 0) + level * 50 + gold + enemiesDefeated * 25 + health - turns;
}
