using Game.Api.Models;

namespace Game.Api.Services;

// Resultaat van een spelactie. In plaats van exceptions te gooien bij een
// ongeldige actie, geeft de service dit object terug. De controller kiest
// daarna de juiste statuscode (200, 400 of 404).
public class GameActionResult
{
    public GameResponse? Game { get; private init; }
    public string? Error { get; private init; }
    public bool NotFound { get; private init; }

    public bool Success => Game != null;

    public static GameActionResult Ok(GameResponse game) => new() { Game = game };
    public static GameActionResult Invalid(string error) => new() { Error = error };
    public static GameActionResult Missing(int gameId) =>
        new() { NotFound = true, Error = $"Game #{gameId} bestaat niet." };
}
