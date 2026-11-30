using Microsoft.AspNetCore.Mvc;
using Game.Api.Models;
using Game.Api.Services;

namespace Game.Api.Controllers;

// De controller regelt alleen HTTP: request ontvangen, service aanroepen,
// statuscode kiezen. Spelregels en database zitten in GameService.
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class GameController : ControllerBase
{
    private readonly GameService _gameService;

    // Constructor injection: ASP.NET Core geeft de geregistreerde GameService mee.
    public GameController(GameService gameService)
    {
        _gameService = gameService;
    }

    // Week 1 (uitgebreid): GET /api/game/status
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

    // Week 2: GET /api/game/info
    [HttpGet("info")]
    public ActionResult<GameInfoResponse> Info()
    {
        return Ok(_gameService.GetInfo());
    }

    // Week 3/4: POST /api/game  -> 201 Created + Location-header naar de nieuwe game
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GameResponse>> Start(StartGameRequest request, CancellationToken ct)
    {
        var game = await _gameService.StartAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = game.Id }, game);
    }

    // Week 4: GET /api/game/{id}
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameResponse>> Get(int id, CancellationToken ct)
    {
        var game = await _gameService.GetAsync(id, ct);
        if (game == null)
        {
            // Problem() maakt een ProblemDetails-response (zelfde formaat als andere fouten).
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Game niet gevonden",
                detail: $"Game #{id} bestaat niet.");
        }

        return Ok(game);
    }

    // Extra: GET /api/game  -> lijst met opgeslagen games om te hervatten
    [HttpGet]
    public async Task<ActionResult<List<GameSummaryResponse>>> GetSaved(CancellationToken ct)
    {
        return Ok(await _gameService.GetSavedAsync(ct));
    }
}
