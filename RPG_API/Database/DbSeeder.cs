using Microsoft.EntityFrameworkCore;
using Game.Domain.Entities;

namespace Game.Domain;

// Vult de tabellen Levels en Enemies bij het starten van de API, en werkt ze bij
// als je hier iets verandert. Hier pas je de kerker aan: namen, vijanden,
// beloningen en volgorde van de ruimtes. Herstart daarna de API.
public static class DbSeeder
{
    private record EnemyData(string Name, string Description, int Health, int Attack, int Defense, int GoldReward);

    private record LevelData(int Number, string Name, string Description, RoomType Type,
        EnemyData? Enemy = null, int Gold = 0, int Potions = 0, int AttackBonus = 0);

    private static readonly LevelData[] Levels =
    {
        new(1, "De Vochtige Gang", "Water druppelt van het plafond. Iets piept in het donker.", RoomType.Enemy,
            new EnemyData("reuzenrat", "Een rat zo groot als een hond, met gele tanden.", 22, 8, 0, 5)),
        new(2, "Oude Voorraadkamer", "Kapotte kisten en een vergeten tas.", RoomType.Treasure,
            Gold: 20, Potions: 1),
        new(3, "Goblinhol", "Het ruikt naar verbrand vlees.", RoomType.Enemy,
            new EnemyData("goblin", "Klein, gemeen en gewapend met een roestig mes.", 32, 10, 1, 10)),
        new(4, "Stille Kapel", "Een warm licht. Hier ben je even veilig.", RoomType.Rest),
        new(5, "Botten-crypte", "Overal liggen botten. Sommige bewegen.", RoomType.Enemy,
            new EnemyData("skeletkrijger", "Rammelende botten met een zwaard die toch nog kunnen slaan.", 42, 13, 2, 15)),
        new(6, "Wapenkamer", "Aan de muur hangt een zwaard dat nog scherp is.", RoomType.Treasure,
            Gold: 30, AttackBonus: 4),
        new(7, "Orkenkamp", "Een kampvuur en het geluid van zware voetstappen.", RoomType.Enemy,
            new EnemyData("ork", "Groot, groen en heel boos.", 55, 15, 3, 25)),
        new(8, "Ondergrondse Bron", "Helder water. Je kunt hier op adem komen en een fles vullen.", RoomType.Rest,
            Potions: 1),
        new(9, "Hal der Geesten", "Een koude wind, terwijl er geen ramen zijn.", RoomType.Enemy,
            new EnemyData("spookridder", "Een doorschijnende ridder die de trap naar beneden bewaakt.", 65, 17, 4, 35)),
        new(10, "Troonzaal", "Op een troon van schedels zit de Kerkerkoning.", RoomType.Boss,
            new EnemyData("Kerkerkoning", "Heerser van de Vergeten Kerker. Hij wacht al eeuwen op jou.", 120, 19, 4, 100)),
    };

    public static void Seed(GameDbContext context)
    {
        var existing = context.Levels.Include(l => l.Enemy).ToDictionary(l => l.Number);

        foreach (var data in Levels)
        {
            // Level zoeken op nummer; bestaat hij nog niet, dan aanmaken.
            if (!existing.TryGetValue(data.Number, out var level))
            {
                level = new Level { Number = data.Number, Name = data.Name };
                context.Levels.Add(level);
            }

            level.Name = data.Name;
            level.Description = data.Description;
            level.RoomType = data.Type;
            level.RewardGold = data.Gold;
            level.RewardPotions = data.Potions;
            level.RewardAttack = data.AttackBonus;

            if (data.Enemy == null)
            {
                level.Enemy = null;
                level.EnemyId = null;
                continue;
            }

            // Vijand van dit level bijwerken, of een nieuwe maken.
            var enemy = level.Enemy ?? new Enemy { Name = data.Enemy.Name };
            enemy.Name = data.Enemy.Name;
            enemy.Description = data.Enemy.Description;
            enemy.Health = data.Enemy.Health;
            enemy.Attack = data.Enemy.Attack;
            enemy.Defense = data.Enemy.Defense;
            enemy.GoldReward = data.Enemy.GoldReward;
            level.Enemy = enemy;
        }

        context.SaveChanges();
    }
}
