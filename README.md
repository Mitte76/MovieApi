# Movie API

Ett REST API för filmer, skådespelare, roller och recensioner, byggt som en övning i ASP.NET Core och Entity Framework Core.

## Teknik

- .NET 10 och ASP.NET Core Web API med controllers
- Entity Framework Core och SQL Server
- OpenAPI och Swagger UI i utvecklingsmiljön

## Kom igång

### Förutsättningar

- .NET 10 SDK
- SQL Server eller SQL Server LocalDB
- EF Core CLI-verktyget `dotnet-ef` för migrationer. Om det saknas kan du installera det med `dotnet tool install --global dotnet-ef`.

Projektets standardanslutning `DefaultConnection` i `MovieApi\appsettings.json` använder SQL Server LocalDB och databasen `MovieDb`. Anpassa anslutningssträngen efter din miljö, gärna via environment variables eller .NET user secrets om den innehåller känsliga uppgifter. `Program.cs` använder `DefaultConnection`.

### Skapa eller uppdatera databasen och starta

Kör från projektets rotmapp:

```powershell
dotnet restore MovieApi\MovieApi.csproj
dotnet ef database update --project MovieApi\MovieApi.csproj --startup-project MovieApi\MovieApi.csproj
dotnet run --project MovieApi\MovieApi.csproj --launch-profile https
```

Migrationer körs **inte** automatiskt vid appstart. Appen kör däremot seedning vid uppstart, så databasen behöver vara uppdaterad innan appen startas. Seedningen innehåller exempel på filmer, detaljer, recensioner, skådespelare, genrer och roller.

Med `https`-profilen är adressen `https://localhost:7228`. Swagger UI finns på `https://localhost:7228/swagger` när appen körs i Development. Om webbläsaren inte litar på utvecklingscertifikatet kan du köra `dotnet dev-certs https --trust`.

## Datamodell

En film har valfria detaljer, flera recensioner och kan tillhöra flera genrer. Filmer och skådespelare kopplas via `MovieActor`, som har en sammansatt nyckel av filmens och skådespelarens ID samt ett valfritt rollnamn. Det innebär att en skådespelare kan ha en koppling per film.

## Endpoints

### Filmer

| Metod | Route | Beskrivning |
| --- | --- | --- |
| GET | `/api/movies` | Lista filmer; stödjer filtrering och valbar inläsning. |
| GET | `/api/movies/{id}` | Hämta en film; stödjer valbar inläsning. |
| GET | `/api/movies/{id}/details` | Hämta film med detaljer, recensioner, skådespelare och genrer. Returnerar 404 om filmen eller dess detaljer saknas. |
| POST | `/api/movies` | Skapa en film. |
| PUT | `/api/movies/{id}` | Uppdatera en film. |
| DELETE | `/api/movies/{id}` | Ta bort en film. |

På list- och ID-anropen kan `showDetails`, `showReviews`, `showActors`, `showRoles`, `showGenre` eller `showAll` sättas till `true`. `showActors` styr `actors` (skådespelarlistan) och `showRoles` styr `movieActors`, som innehåller rollnamn. `GET /api/movies/{id}` stödjer `showActors`; kontrollera att listanropet gör det i samma utsträckning. Fält för data som inte laddats kan vara tomma listor eller `null`.

Filmlistan kan även filtreras med `genre`, `year` och `actor`. Dessa jämförs med hela värdet; jämförelsens skiftlägeskänslighet beror på databasens kollation.

```http
GET /api/movies?showRoles=true&genre=Crime&year=1992&actor=Harvey%20Keitel
GET /api/movies/2?showAll=true
```

### Genrer

| Metod | Route | Beskrivning |
| --- | --- | --- |
| GET | `/api/genres` | Lista alla genrer. |
| GET | `/api/genres/{id}` | Hämta en genre. |
| POST | `/api/genres` | Skapa en genre. Namnet måste vara unikt. |
| PUT | `/api/genres/{id}` | Uppdatera en genres namn. Namnet måste vara unikt. |
| DELETE | `/api/genres/{id}` | Ta bort en genre och dess kopplingar till filmer. |

Exempel på att skapa eller uppdatera en genre:

```http
POST /api/genres
Content-Type: application/json
```

```json
{
  "genreName": "Science Fiction"
}
```

### Skådespelare och filmkopplingar

| Metod | Route | Beskrivning |
| --- | --- | --- |
| GET | `/api/actors` | Lista skådespelare; `includeMovies=true` inkluderar filmer. |
| GET | `/api/actors/{id}` | Hämta en skådespelare. |
| POST | `/api/actors` | Skapa en skådespelare. |
| PUT | `/api/actors/{id}` | Uppdatera en skådespelare. |
| DELETE | `/api/actors/{id}` | Ta bort en skådespelare. |
| POST | `/api/movies/{movieId}/actors` | Koppla en skådespelare till en film med rollnamn. |
| POST | `/api/movies/{movieId}/actors/{actorId}` | Koppla en skådespelare utan rollnamn. |
| PUT | `/api/movies/{movieId}/actors/{actorId}` | Ändra rollnamnet på en befintlig koppling. |

Vid `GET /api/actors` utelämnas `movies` om `includeMovies` är `false`. Om den är `true` returneras en lista, även när den är tom.

Exempel: lägg till en befintlig skådespelare till en befintlig film:

```http
POST /api/movies/2/actors
Content-Type: application/json
```

```json
{
  "actorId": 8,
  "role": "Pontius Pilate"
}
```

En redan befintlig film–skådespelarkoppling ger `409 Conflict`. Ändra i stället rollen med:

```http
PUT /api/movies/2/actors/8
Content-Type: application/json
```

```json
{
  "role": "Pontius Pilate"
}
```

### Recensioner

| Metod | Route | Beskrivning |
| --- | --- | --- |
| GET | `/api/reviews` | Lista recensioner. |
| GET | `/api/reviews/{id}` | Hämta en recension. |
| POST | `/api/reviews` | Skapa en recension med filmens ID i body. |
| PUT | `/api/reviews/{id}` | Uppdatera en recension. |
| DELETE | `/api/reviews/{id}` | Ta bort en recension. |

```http
POST /api/reviews
Content-Type: application/json
```

```json
{
  "movieId": 2,
  "rating": 5,
  "reviewerName": "Anna",
  "comment": "En bra film."
}
```

Betyg måste vara mellan 1 och 5. Skapande returnerar normalt `201 Created`, uppdatering och borttagning `204 No Content`, ogiltig indata `400 Bad Request` och saknade resurser `404 Not Found`.

## TODO

### Skådespelare

- [ ] Lägg till stöd för `includeMovies=true` på `GET /api/actors/{id}`. Utan flaggan ska `movies` utelämnas; med flaggan ska `movies` returneras, även som `[]` när skådespelaren saknar filmer.

### Filmer

- [ ] Uppdatera DTO-mappningen för `GET /api/movies`, så att `showDetails`, `showReviews`, `showActors`, `showRoles` och `showGenre` styr vilka relaterade fält som tas med i svaret. Utelämna fält som inte efterfrågas; returnera `[]` om en efterfrågad samling saknar data.
- [ ] Uppdatera DTO-mappningen för `GET /api/movies/{id}` med samma beteende som filmlistan, inklusive `showAll`.
- [ ] Verifiera att `GET /api/movies/{id}/details` fortsatt returnerar alla sina relaterade fält, eftersom endpointen alltid laddar dessa data och saknar valbara include-flaggor.

### Recensioner

- [ ] Lägg till `GET /api/movies/{movieId}/reviews`, så klienten kan hämta recensioner för en specifik film.
- [ ] Lägg till `POST /api/movies/{movieId}/reviews`, så filmens ID kommer från routen i stället för request-body.

### Indata och validering

- [ ] Skapa separata create/update-DTO:er för Actor i stället för att ta emot `Actor`-entiteten direkt i POST/PUT.
- [ ] Skapa en update-DTO för Review och använd DTO:er i stället för att ta emot `Review`-entiteten direkt i PUT. Bestäm uttryckligen om en recension får flyttas till en annan film.

### Tester

- [ ] Lägg till tester för valbar inläsning: fält utelämnas när flaggan är av, och efterfrågade tomma samlingar returneras som `[]`.
- [ ] Lägg till tester för MovieActor: skapa koppling, ändra roll, saknad film/skådespelare och konflikt när kopplingen redan finns.

