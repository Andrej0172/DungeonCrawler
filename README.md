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

## Het spel

Je begint bij de ingang en daalt af door **10 levels**. Elk level heeft één ruimte:

| Level | Ruimte | Wat gebeurt er |
|-------|--------|----------------|
| 1 | De Vochtige Gang | Gevecht: reuzenrat |
| 2 | Oude Voorraadkamer | Schat: 20 goud + 1 drankje |
| 3 | Goblinhol | Gevecht: goblin |
| 4 | Stille Kapel | Rustplaats |
| 5 | Botten-crypte | Gevecht: skeletkrijger |
| 6 | Wapenkamer | Schat: 30 goud + aanval +4 |
| 7 | Orkenkamp | Gevecht: ork |
| 8 | Ondergrondse Bron | Rustplaats + 1 drankje |
| 9 | Hal der Geesten | Gevecht: spookridder |
| 10 | Troonzaal | Eindbaas: Kerkerkoning |

**Regels** (allemaal in `RPG_API/Services/GameRules.cs`):
- Je kunt pas verder als de ruimte is afgerond (vijand verslagen).
- Aanvallen: schade = aanval − verdediging (min. 1), ±2 willekeurig, 15% kans op een voltreffer (×2).
  Daarna slaat de vijand terug.
- Na elke verslagen vijand: goud, +1 aanval en +5 maximaal leven.
- Drankje: +40 leven. In een gevecht kost het een beurt (de vijand slaat terug).
- Rustplaats: één keer rusten, +50% van je maximale leven.
- **Eigen spelregel - Woede:** is je leven lager dan 30% van je maximum, dan doe je 50% meer schade.
  Zo kan een bijna verloren gevecht nog omslaan.
- Leven op 0 = verloren. Kerkerkoning verslagen = gewonnen. Afgeronde games komen in de highscores.

De levels en vijanden staan in de database (tabellen `Levels` en `Enemies`) en worden bij het
starten gevuld/bijgewerkt vanuit `RPG_API/Database/DbSeeder.cs`. Wil je de kerker aanpassen, verander
dan dat bestand en herstart de API.

## Endpoints

| Methode | URL                  | Wat                                        | Status          |
|---------|----------------------|--------------------------------------------|-----------------|
| GET     | `/api/game/status`   | API werkt? Database bereikbaar?            | 200             |
| GET     | `/api/game/info`     | Spelinformatie (titel, levels, startwaarden) | 200           |
| POST    | `/api/game`          | Nieuwe game starten (`{ "playerName": "..." }`) | 201 / 400    |
| GET     | `/api/game/{id}`     | Game ophalen / hervatten                   | 200 / 404       |
| GET     | `/api/game`          | Opgeslagen (niet afgeronde) games          | 200             |
| GET     | `/api/game/highscores` | Top 10 afgeronde games                   | 200             |
| POST    | `/api/game/{id}/move`   | Naar het volgende level                 | 200 / 400 / 404 |
| POST    | `/api/game/{id}/attack` | Aanvallen (vijand slaat terug)          | 200 / 400 / 404 |
| POST    | `/api/game/{id}/potion` | Drankje drinken                         | 200 / 400 / 404 |
| POST    | `/api/game/{id}/rest`   | Rusten in een rustplaats                | 200 / 400 / 404 |

Elke game-response bevat `availableActions` (wat mag de speler nu?) en `events` (wat is er gebeurd?).
De console toont alleen de acties die de API toestaat; een ongeldige actie geeft `400` met uitleg.

Voorbeelden staan in `RPG_API/RPG_API.http` (in VS Code op "Send Request" klikken).

## Projectstructuur

```
RPG_API/
  Controllers/GameController.cs      HTTP: requests ontvangen, statuscodes kiezen
  Services/GameService.cs            Starten, ophalen, lijsten, highscores
  Services/MovementService.cs        Bewegen naar het volgende level, rusten
  Services/CombatService.cs          Aanvallen, tegenaanval, drankjes, winst/verlies
  Services/GameRules.cs              Alle spelregels en getallen (incl. eigen regel Woede)
  Services/GameMapper.cs             Entity -> DTO + welke acties mogen
  Services/GameActionResult.cs       Resultaat van een actie (gelukt / ongeldig / niet gevonden)
  Models/GameDtos.cs                 DTO's: JSON-contract met de console (+ validatie)
  Entities/                          Player, Game, Level, Enemy (databasetabellen)
  Database/GameDbContext.cs          EF Core-context en relaties
  Database/DbSeeder.cs               De 10 levels en vijanden
  Database/GameQueries.cs            Gedeelde queries (game + speler, level + vijand)
  Migrations/                        InitialGame, AddGameplay
  Middleware/RequestLoggingMiddleware.cs   Logt elke request met statuscode en duur
  Middleware/GameExceptionHandler.cs       Zet fouten om naar nette JSON (ProblemDetails)
  Exceptions/GameExceptions.cs       Eigen exception voor spelregels
RPG_Console/
  Program.cs                         Menu en flow
  Services/GameApiClient.cs          Alle HTTP-aanroepen + foutafhandeling
  Models/ConsoleDtos.cs              Eigen DTO's (zelfde JSON-velden als de API)
  Ui/ConsoleUi.cs                    Kleuren, kopjes, levensbalk
  Ui/GameScreen.cs                   Speelscherm: status, vijand, gebeurtenissen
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
- Volledige gameplay: bewegen, gevechten met tegenaanval, schatkamers, rustplaatsen, drankjes,
  sterker worden, winst/verlies, highscores en de eigen spelregel Woede.
- Services opgesplitst in `GameService`, `MovementService` en `CombatService`.
- Spelacties gebruiken `GameActionResult` in plaats van exceptions, zodat de debugger niet
  pauzeert bij een gewone ongeldige actie.
- `CombatService` krijgt `Random` via dependency injection (testbaar met een vaste seed).
- Moeilijkheid afgesteld met een simulatie: met slim drankjesgebruik win je ongeveer 3 van de 4 keer.

Meer uitleg per week (antwoorden op de vragen uit de opdrachten): zie [`docs/UITLEG.md`](docs/UITLEG.md).
