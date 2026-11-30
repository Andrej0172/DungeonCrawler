# De Vergeten Kerker - Dungeon Crawler

Schoolproject Framework leerjaar 2, periode 2 (MBO Utrecht). Een dungeon crawler in C#/.NET:
een console-applicatie praat via HTTP/JSON met een ASP.NET Core Web API, die de toestand
opslaat in MySQL met Entity Framework Core.

```
Console  →  HTTP/JSON  →  Controller  →  Service  →  EF Core  →  MySQL
(RPG_Console)             (RPG_API)
```

## Starten

**Nodig:** .NET 10 SDK of nieuwer, en MySQL (bijvoorbeeld via Wampserver) op `localhost:3306`.

1. Start MySQL (Wampserver groen).
2. Controleer de connection string in `RPG_API/appsettings.Development.json`
   (standaard: gebruiker `root`, geen wachtwoord, database `ConsoleGame`).
3. Start de API vanuit de map `DungeonCrawler`:
   ```
   dotnet run --project RPG_API --launch-profile http
   ```
   De API luistert op `http://localhost:5265`. Bij de eerste start in Development maakt hij de
   database en tabellen automatisch aan (migrations). Handmatig kan ook:
   ```
   dotnet ef database update --project RPG_API --startup-project RPG_API
   ```
4. Start de console in een tweede terminal:
   ```
   dotnet run --project RPG_Console
   ```
   Draait de API op een andere poort? Zet dan eerst `$env:DUNGEON_API_URL="http://localhost:POORT"`.

In VS Code kun je ook via **Run and Debug → "API + Console"** beide tegelijk met de debugger
starten (zie `.vscode/launch.json`).

## Endpoints

| Methode | URL                  | Wat                                        | Status          |
|---------|----------------------|--------------------------------------------|-----------------|
| GET     | `/api/game/status`   | API werkt? Database bereikbaar?            | 200             |
| GET     | `/api/game/info`     | Spelinformatie (titel, levels, startwaarden) | 200           |
| POST    | `/api/game`          | Nieuwe game starten (`{ "playerName": "..." }`) | 201 / 400    |
| GET     | `/api/game/{id}`     | Game ophalen / hervatten                   | 200 / 404       |
| GET     | `/api/game`          | Opgeslagen (niet afgeronde) games          | 200             |

Voorbeelden staan in `RPG_API/RPG_API.http` (in VS Code op "Send Request" klikken).

## Projectstructuur

```
RPG_API/
  Controllers/GameController.cs      HTTP: requests ontvangen, statuscodes kiezen
  Services/GameService.cs            Spelregels en database-acties
  Models/GameDtos.cs                 DTO's: JSON-contract met de console (+ validatie)
  Entities/Player.cs, Game.cs        Databasetabellen
  Database/GameDbContext.cs          EF Core-context en relaties
  Migrations/                        Databasestructuur (InitialGame)
  Middleware/RequestLoggingMiddleware.cs   Logt elke request met statuscode en duur
  Middleware/GameExceptionHandler.cs       Zet fouten om naar nette JSON (ProblemDetails)
  Exceptions/GameExceptions.cs       Eigen exception voor spelregels
RPG_Console/
  Program.cs                         Menu en flow
  Services/GameApiClient.cs          Alle HTTP-aanroepen + foutafhandeling
  Models/ConsoleDtos.cs              Eigen DTO's (zelfde JSON-velden als de API)
  Ui/ConsoleUi.cs                    Kleuren, kopjes, levensbalk
  Oefeningen/DebugOefening.cs        Oefening uit "Debuggen in C#"
```

## Gebruikte code en eigen aanpassingen

**Overgenomen uit de lesstof/voorbeeldrepository:** opzet van `Program.cs` (Main/Configure/
ConfigureServices), `GameController` met constructor injection, `StartGameRequest`/`GameResponse`,
de entities `Player` en `Game`, `GameDbContext`, EF Core-registratie en de `Include`-query.

**Zelf uitgewerkt / toegevoegd:**
- `GetInfo`, `StartAsync`, `GetAsync` en `GetSavedAsync` in `GameService` (de spelregels).
- Validatie van de spelernaam (2-20 tekens, alleen letters) in de DTO en in de service.
- `POST /api/game` geeft `201 Created` met een `Location`-header; onbekende game geeft `404`.
- Extra endpoint `GET /api/game` om opgeslagen games te kiezen bij hervatten.
- `/api/game/status` controleert ook of de database bereikbaar is.
- Request-logging middleware en centrale foutafhandeling met ProblemDetails.
- `CreatedAt`/`LastPlayedAt` op `Game`, index op `LastPlayedAt`, UTC-opslag van datums.
- Console: aparte `GameApiClient`, nette meldingen als de API uit staat (geen crash),
  kleuren en levensbalk, keuzelijst bij hervatten, API-adres instelbaar.
- Automatisch migrations toepassen bij starten in Development.

Meer uitleg per week (antwoorden op de vragen uit de opdrachten): zie [`docs/UITLEG.md`](docs/UITLEG.md).
