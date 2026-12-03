using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RPG_API.Migrations
{
    /// <inheritdoc />
    public partial class AddGameplay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Players: gevechts- en inventarisgegevens ---
            migrationBuilder.AddColumn<int>(
                name: "Defense", table: "Players", type: "int", nullable: false, defaultValue: 2);
            migrationBuilder.AddColumn<int>(
                name: "Gold", table: "Players", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(
                name: "Potions", table: "Players", type: "int", nullable: false, defaultValue: 2);

            // --- Games: toestand van het spel ---
            migrationBuilder.AddColumn<int>(
                name: "CurrentEnemyHealth", table: "Games", type: "int", nullable: true);
            // Bestaande games krijgen RoomCleared = true, zodat ze gewoon verder kunnen.
            migrationBuilder.AddColumn<bool>(
                name: "RoomCleared", table: "Games", type: "tinyint(1)", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>(
                name: "HasRested", table: "Games", type: "tinyint(1)", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<int>(
                name: "Turns", table: "Games", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<int>(
                name: "EnemiesDefeated", table: "Games", type: "int", nullable: false, defaultValue: 0);

            // --- Nieuwe tabellen ---
            migrationBuilder.CreateTable(
                name: "Enemies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Description = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Health = table.Column<int>(type: "int", nullable: false),
                    Attack = table.Column<int>(type: "int", nullable: false),
                    Defense = table.Column<int>(type: "int", nullable: false),
                    GoldReward = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enemies", x => x.Id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Levels",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Description = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    RoomType = table.Column<int>(type: "int", nullable: false),
                    EnemyId = table.Column<int>(type: "int", nullable: true),
                    RewardGold = table.Column<int>(type: "int", nullable: false),
                    RewardPotions = table.Column<int>(type: "int", nullable: false),
                    RewardAttack = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Levels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Levels_Enemies_EnemyId",
                        column: x => x.EnemyId,
                        principalTable: "Enemies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Levels_EnemyId",
                table: "Levels",
                column: "EnemyId");

            migrationBuilder.CreateIndex(
                name: "IX_Levels_Number",
                table: "Levels",
                column: "Number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Levels");
            migrationBuilder.DropTable(name: "Enemies");

            migrationBuilder.DropColumn(name: "Defense", table: "Players");
            migrationBuilder.DropColumn(name: "Gold", table: "Players");
            migrationBuilder.DropColumn(name: "Potions", table: "Players");

            migrationBuilder.DropColumn(name: "CurrentEnemyHealth", table: "Games");
            migrationBuilder.DropColumn(name: "RoomCleared", table: "Games");
            migrationBuilder.DropColumn(name: "HasRested", table: "Games");
            migrationBuilder.DropColumn(name: "Turns", table: "Games");
            migrationBuilder.DropColumn(name: "EnemiesDefeated", table: "Games");
        }
    }
}
