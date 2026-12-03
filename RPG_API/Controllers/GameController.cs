using Microsoft.AspNetCore.Mvc;
using Game.Api.Models;
using Game.Api.Services;

namespace Game.Api.Controllers;

// De controller regelt alleen HTTP: request ontvangen, service aanroepen,
// statuscode kiezen. Spelregels en database zitten in de services.
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class GameController : ControllerBase
{
    private readonly GameService _gameService;
    private readonly MovementService _movementService;
    private readonly CombatService _combatService;

    // Constructor injection: ASP.NET Core geeft de geregistreerde services mee.
    public GameController(GameService gameService, MovementService movementService, CombatService combatService)
    {
        _gameService = gameService;
        _movementService = movementService;
        _combatService = combatService;
    }

    // GET /api/game/status
    [HttpGet("status")]
    public async Task<ActionResult<StatusResponse>> Status(CancellationToken ct)
    {
        var dbOnline = await _gameService.IsDatabaseOnlineAsync(ct);
        return Ok(new StatusResponse
        {
            Message = dbOnline ? "API werkt" : "API werkt, maar de database is niet bereikbaar",
            DatabaseOnline = dbOnline,
            ServerTime = DateTime.UtcNow
        });
    }

    // GET /api/game/info
    [HttpGet("info")]
    public ActionResult<GameInfoResponse> Info()
    {
        return Ok(_gameService.GetInfo());
    }

    // GET /api/game/highscores
    [HttpGet("highscores")]
    public async Task<ActionResult<List<HighscoreResponse>>> Highscores(CancellationToken ct)
    {
        return Ok(await _gameService.GetHighscoresAsync(ct));
    }

    // POST /api/game  -> 201 Created + Location-header naar de nieuwe game
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GameResponse>> Start(StartGameRequest request, CancellationToken ct)
    {
        var game = await _gameService.StartAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = game.Id }, game);
    }

    // GET /api/game  -> opgeslagen games om te hervatten
    [HttpGet]
    public async Task<ActionResult<List<GameSummaryResponse>>> GetSaved(CancellationToken ct)
    {
        return Ok(await _gameService.GetSavedAsync(ct));
    }

    // GET /api/game/{id}
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameResponse>> Get(int id, CancellationToken ct)
    {
        var game = await _gameService.GetAsync(id, ct);
        if (game == null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Game niet gevonden", detail: $"Game #{id} bestaat niet.");
        }

        return Ok(game);
    }

    // ===== Spelacties =====

    // POST /api/game/{id}/move
    [HttpPost("{id:int}/move")]
    public async Task<ActionResult<GameResponse>> Move(int id, CancellationToken ct) =>
        ToActionResult(await _movementService.MoveAsync(id, ct));

    // POST /api/game/{id}/rest
    [HttpPost("{id:int}/rest")]
    public async Task<ActionResult<GameResponse>> Rest(int id, CancellationToken ct) =>
        ToActionResult(await _movementService.RestAsync(id, ct));

    // POST /api/game/{id}/attack
    [HttpPost("{id:int}/attack")]
    public async Task<ActionResult<GameResponse>> Attack(int id, CancellationToken ct) =>
        ToActionResult(await _combatService.AttackAsync(id, ct));

    // POST /api/game/{id}/potion
    [HttpPost("{id:int}/potion")]
    public async Task<ActionResult<GameResponse>> Potion(int id, CancellationToken ct) =>
        ToActionResult(await _combatService.UsePotionAsync(id, ct));

    // Vertaalt het resultaat van een spelactie naar een HTTP-response:
    // gelukt -> 200, game bestaat niet -> 404, actie niet toegestaan -> 400.
    private ActionResult<GameResponse> ToActionResult(GameActionResult result)
    {
        if (result.Success)
            return Ok(result.Game);

        if (result.NotFound)
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Game niet gevonden", detail: result.Error);

        return Problem(statusCode: StatusCodes.Status400BadRequest,
            title: "Ongeldige actie", detail: result.Error);
    }
}
