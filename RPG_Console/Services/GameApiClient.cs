using System.Net;
using System.Net.Http.Json;
using RPG_Console.Models;

namespace RPG_Console.Services;

// Resultaat van een API-aanroep: óf een waarde, óf een foutmelding voor de speler.
public record ApiResult<T>(T? Value, string? Error)
{
    public bool Success => Error == null;
    public static ApiResult<T> Ok(T value) => new(value, null);
    public static ApiResult<T> Fail(string error) => new(default, error);
}

// Alle HTTP-communicatie met de API zit in deze class. Program.cs (het menu)
// weet daardoor niets van URL's, statuscodes of JSON.
public class GameApiClient
{
    private readonly HttpClient _client;

    public GameApiClient(HttpClient client)
    {
        _client = client;
    }

    public string BaseAddress => _client.BaseAddress?.ToString() ?? "";

    public Task<ApiResult<StatusDto>> GetStatusAsync() =>
        SendAsync<StatusDto>(() => _client.GetAsync("/api/game/status"));

    public Task<ApiResult<GameInfoDto>> GetInfoAsync() =>
        SendAsync<GameInfoDto>(() => _client.GetAsync("/api/game/info"));

    public Task<ApiResult<GameDto>> StartGameAsync(string playerName) =>
        SendAsync<GameDto>(() => _client.PostAsJsonAsync("/api/game", new { playerName }));

    public Task<ApiResult<GameDto>> GetGameAsync(int id) =>
        SendAsync<GameDto>(() => _client.GetAsync($"/api/game/{id}"));

    public Task<ApiResult<List<GameSummaryDto>>> GetSavedGamesAsync() =>
        SendAsync<List<GameSummaryDto>>(() => _client.GetAsync("/api/game"));

    public Task<ApiResult<List<HighscoreDto>>> GetHighscoresAsync() =>
        SendAsync<List<HighscoreDto>>(() => _client.GetAsync("/api/game/highscores"));

    // Spelacties: "move", "attack", "rest" of "potion" -> POST /api/game/{id}/{action}
    // De API controleert of de actie op dit moment mag.
    public Task<ApiResult<GameDto>> DoActionAsync(int gameId, string action) =>
        SendAsync<GameDto>(() => _client.PostAsync($"/api/game/{gameId}/{action}", content: null));

    // Eén plek voor verzenden + foutafhandeling:
    // - API niet bereikbaar  -> duidelijke melding i.p.v. een crash
    // - 4xx/5xx              -> melding uit de ProblemDetails van de API
    private static async Task<ApiResult<T>> SendAsync<T>(Func<Task<HttpResponseMessage>> send)
    {
        try
        {
            using var response = await send();

            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<T>();
                return value is null
                    ? ApiResult<T>.Fail("De API stuurde een leeg antwoord.")
                    : ApiResult<T>.Ok(value);
            }

            return ApiResult<T>.Fail(await ReadErrorAsync(response));
        }
        catch (HttpRequestException)
        {
            return ApiResult<T>.Fail("De API is niet bereikbaar. Staat RPG_API aan?");
        }
        catch (TaskCanceledException)
        {
            return ApiResult<T>.Fail("De API reageert niet (time-out).");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDto>();
            if (problem?.Errors is { Count: > 0 })
            {
                // Validatiefouten: alle meldingen achter elkaar.
                return string.Join(" ", problem.Errors.SelectMany(e => e.Value));
            }
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return problem.Detail;
            }
            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return problem.Title;
            }
        }
        catch
        {
            // Geen JSON in de foutresponse: val terug op de statuscode.
        }

        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => "Niet gevonden.",
            HttpStatusCode.BadRequest => "Ongeldige invoer.",
            _ => $"Fout van de server ({(int)response.StatusCode})."
        };
    }
}
