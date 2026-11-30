# Uitleg per week

Antwoorden op de vragen uit de weekopdrachten van periode 2. Gebruik dit als spiekbrief voor het
beoordelingsgesprek, maar zorg dat je het zelf kunt laten zien met de debugger.

---

## Week 2 - Console verbinden met de API

### Client en server
- **Client:** RPG_Console. Die stuurt het request.
- **Server:** RPG_API. Die ontvangt het request en stuurt een response terug.

### Een request uitgelegd (menu-optie 3, Spelinformatie)
| Onderdeel  | Waarde |
|------------|--------|
| Methode    | `GET` (gegevens opvragen, verandert niets) |
| URL        | `http://localhost:5265/api/game/info` |
| Statuscode | `200 OK` |
| JSON       | `{"title":"De Vergeten Kerker","description":"...","totalLevels":10,"startHealth":100,"startAttack":10,"version":"0.4 (week 4)"}` |

De console zet die JSON om naar een `GameInfoDto`. De veldnamen moeten overeenkomen
(`title` ↔ `Title`; hoofdletters maken niet uit).

### Volgorde (breakpoints in `Info` en `GetInfo`)
1. Console: `GameApiClient.GetInfoAsync()` stuurt `GET /api/game/info`.
2. API: `GameController.Info()` wordt aangeroepen (breakpoint 1).
3. Controller roept `_gameService.GetInfo()` aan (breakpoint 2).
4. Service maakt een `GameInfoResponse`.
5. Controller geeft `Ok(...)` terug: ASP.NET Core maakt er JSON van met status 200.
6. Console leest de JSON en toont de waarden.

### AddScoped en de constructor
- `builder.Services.AddScoped<GameService>()` registreert de service in de
  dependency-injection-container. **Scoped** = één instantie per HTTP-request.
- De controller vraagt de service in zijn **constructor**. ASP.NET Core maakt de
  `GameService` (en de `GameDbContext` die hij nodig heeft) en geeft die mee. Dit heet
  *constructor injection*. Je schrijft dus nooit `new GameService()`.
- **Registratie weglaten:** bij het eerste request crasht de API met
  `InvalidOperationException: Unable to resolve service for type 'GameService'`
  en krijgt de console een 500-fout.

### API stoppen
De console crasht niet. `GameApiClient` vangt de `HttpRequestException` op en toont:
*"De API is niet bereikbaar. Staat RPG_API aan?"*

### Waarde aanpassen
Verander in `GameService.GetInfo()` bijvoorbeeld `Title`, start de API opnieuw en kies
in de console optie 3. Je ziet direct de nieuwe titel: de console haalt de gegevens
elke keer live op.

---

## Week 3 - DTO's en POST

### Wat is een DTO?
Een *Data Transfer Object* is het afgesproken JSON-formaat tussen console en API.
De API heeft `Models/GameDtos.cs`, de console heeft eigen kopieën in
`Models/ConsoleDtos.cs`. De console heeft **geen** referentie naar het API-project: het
enige contract is de JSON.

### POST /api/game
- `[HttpPost]` + `[Route("api/[controller]")]` geeft `POST /api/game`.
- `[ApiController]` leest de JSON-body in als `StartGameRequest` en controleert de
  validatie-attributen (`[Required]`, `[StringLength]`, `[RegularExpression]`).
  Klopt de invoer niet, dan geeft de API automatisch `400 Bad Request` en wordt de
  controller niet eens aangeroepen.
- Geldige invoer geeft `201 Created` met een `Location`-header naar `/api/game/{id}`.

### Getest
| Invoer      | Resultaat |
|-------------|-----------|
| `Andrej`    | 201, game wordt opgeslagen |
| *(leeg)*    | 400: "Een spelernaam is verplicht." |
| `123`       | 400: "De naam mag alleen letters ... bevatten" |
| `A`         | Console geeft meteen een melding (controle aan de client-kant) |

De naam wordt dubbel gecontroleerd: in de console (snelle feedback) en in de API
(de server vertrouwt de client nooit).

### Taakverdeling voor later
| Taak     | Console | Controller | Service |
|----------|---------|------------|---------|
| Starten  | Naam vragen, resultaat tonen | `POST /api/game`, 201/400 | Speler + game maken, opslaan |
| Hervatten| Lijst tonen, nummer kiezen | `GET /api/game/{id}`, 200/404 | Game laden met speler |
| Bewegen  | Richting/keuze vragen, nieuwe ruimte tonen | `POST /api/game/{id}/move` | Mag de speler bewegen? Volgend level/ruimte bepalen, opslaan |
| Vechten  | Aanvallen kiezen, gevechtsverloop tonen | `POST /api/game/{id}/attack` | Schade berekenen, tegenaanval, winst/verlies, opslaan |

**Verdeling over services:** nu zit alles in één `GameService`. Zodra bewegen en vechten
erbij komen, splits ik op zoals in de repository: `GameStartService` (starten/hervatten),
`MovementService` (bewegen, ruimtes) en `CombatService` (gevechten). `GameService` blijft
het aanspreekpunt voor de controller. Zo blijft elke class klein en over één onderwerp gaan.

---

## Week 4 - Database met EF Core

### Relatie Player - Game

```mermaid
erDiagram
    Players ||--o{ Games : "heeft"
    Players {
        int Id PK
        varchar(20) Name
        int Health
        int Attack
        int MaxHealth
    }
    Games {
        int Id PK
        int PlayerId FK
        varchar(100) CurrentLocation
        int CurrentLevel
        bool IsFinished
        bool IsWon
        datetime CreatedAt
        datetime LastPlayedAt
    }
```

- **Eén Player heeft nul of meer Games** (1 : n).
- `Game.PlayerId` is de **foreign key** naar `Players.Id`.
- `Game.Player` en `Player.Games` zijn **navigation properties**: daarmee loop je in C#
  van de game naar de speler en terug.
- `virtual` + `UseLazyLoadingProxies()`: EF Core kan gekoppelde gegevens laden zodra je ze
  gebruikt. In `GetAsync` laad ik de speler toch direct mee met `.Include(g => g.Player)`,
  zodat het in één query gebeurt.
- Verwijder je een speler, dan verdwijnen zijn games ook (`OnDelete(Cascade)`).

### Records controleren (phpMyAdmin via Wampserver)
```sql
SELECT * FROM Players;
SELECT g.Id, p.Name, g.CurrentLevel, g.CurrentLocation, g.LastPlayedAt
FROM Games g JOIN Players p ON p.Id = g.PlayerId;
```

### Opslaan (StartAsync)
1. Request ontvangen (`StartGameRequest`).
2. Voorwaarden controleren (naam).
3. `Player` en `Game` maken; `game.Player = player`.
4. `_context.Games.Add(game)` + `await _context.SaveChangesAsync()`. EF Core maakt
   eerst de speler aan, vult dan `PlayerId` in en maakt daarna de game.
5. `GameResponse` maken met het nieuwe game-ID (DTO, geen entity naar de console).

### Bewaard na herstart
Getest: game gestart, API afgesloten en opnieuw gestart: de game stond nog in de lijst
(`GET /api/game`) met hetzelfde id, dezelfde naam en hetzelfde level. Probeer het zelf ook
via de console met "Game hervatten".

### Migrations
`Migrations/20261130101500_InitialGame.cs` maakt de tabellen `Players` en `Games`.
De `ModelSnapshot` is de laatste bekende stand van het model; bij een volgende
`dotnet ef migrations add` vergelijkt EF Core het model daarmee om de verschillen te vinden.
