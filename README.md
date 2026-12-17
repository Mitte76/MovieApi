# Movie API

Ett REST API för filmer, skådespelare, roller och recensioner, byggt som en övning i ASP.NET Core och Entity Framework Core.

## Teknik

- .NET 10 och ASP.NET Core Web API med controllers
- Entity Framework Core och SQL Server
- OpenAPI och Swagger UI i utvecklingsmiljön

## Projektstruktur och lagergränser

Lösningen är indelad i lager med beroenden in mot kärnan:

| Projekt | Ansvar och beroenden |
| --- | --- |
| `MovieApi` | API-värd, uppstart, konfiguration och middleware. Kopplar ihop `MovieData`, `MovieServices` och `MoviePresentation`. |
| `MovieCore` | Entiteter, DTO:er samt repository- och Unit of Work-kontrakt. |
| `MovieData` | EF Core, databas, migrationer, seedning och repositories. Refererar till `MovieCore`. |
| `MovieServiceContracts` | Servicegränssnitt och `IServiceManager`. Refererar till `MovieCore`. |
| `MovieServices` | Serviceimplementationer och DTO-mappning. Refererar till `MovieCore` och `MovieServiceContracts`. |
| `MoviePresentation` | Versionerade controllers och concurrency action filter. Refererar till `MovieCore` och `MovieServiceContracts`; API-värden laddar dess controllers via MVC application parts. |

Controllers använder `IServiceManager` för API-operationer. `MovieApi` registrerar services och Unit of Work i dependency injection och ansvarar för middleware och uppstart.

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
dotnet ef database update --project MovieData\MovieData.csproj --startup-project MovieApi\MovieApi.csproj
dotnet run --project MovieApi\MovieApi.csproj --launch-profile https
```

Migrationer körs **inte** automatiskt vid appstart. Appen kör däremot seedning vid uppstart, så databasen behöver vara uppdaterad innan appen startas. Seedningen innehåller exempel på filmer, detaljer, recensioner, skådespelare, genrer och roller.

Migrationen `ReplaceMovieYearWithReleaseDate` kräver en databas utan filmer: ett år räcker inte för att avgöra det riktiga premiärdatumet. Säkerhetskopiera befintliga data och hantera dem separat innan en befintlig databas uppdateras; migrationen avbryts om filmer finns. Även återställning av migrationen kräver en databas utan filmer för att undvika att datum går förlorade. För en ny tom utvecklingsdatabas skapas filmexemplen med sina premiärdatum av seedningen vid appstart.

Migrationen `ReplaceBudgetWithRange` konverterar de tidigare seedbudgetarna, tom text till okänd budget och icke-negativa heltal till exakta belopp. Annan budgettext måste hanteras manuellt innan uppgradering; migrationen avbryts annars utan att ta bort värdet. Säkerhetskopiera databasen före uppgradering. Återställning av migrationen stoppas om något intervall har olika gränser, eftersom det gamla fältet inte kan representera intervallet. Vid återställning av exakta belopp skrivs talet tillbaka som siffertext; tidigare visningsformat, exempelvis `$4 million`, återskapas inte.

Migrationen `MakeMovieTitleUnique` avbryts om befintliga filmtitlar krockar enligt den nya titelregeln. Åtgärda sådana dubbletter manuellt innan migrationen körs; inga filmer tas bort automatiskt.

Med `https`-profilen är adressen `https://localhost:7228`. Swagger UI finns på `https://localhost:7228/swagger` när appen körs i Development. Välj V1 eller V2 i Swagger UI för att se respektive versions endpoints. JSON-dokumenten finns på `/swagger/v1/swagger.json` och `/swagger/v2/swagger.json`. API-routen kräver ett versionssegment, till exempel `/api/v1/movies` eller `/api/v2/movies`; anrop utan versionssegment, exempelvis `/api/movies`, ger `404 Not Found`. En okänd versionsroute, exempelvis `/api/v3/movies`, ger också `404 Not Found` eftersom ingen endpoint är registrerad för versionen. V1 är standardversionen i versionskonfigurationen, men den används inte för att skapa en route utan versionssegment. Om webbläsaren inte litar på utvecklingscertifikatet kan du köra `dotnet dev-certs https --trust`.

Publika kontrakt, modeller, DTO:er och controller-actions har XML-dokumentation. Swagger läser XML-filerna från `MovieCore` och `MoviePresentation`, så sammanfattningar och DTO-fältbeskrivningar visas i OpenAPI-dokumenten.

### Kodreferens med DocFX

Utöver Swagger kan DocFX generera en dokumentationswebbplats med projektguiden och en kodreferens för produktionsprojekten. Kör från projektets rotmapp:

```powershell
dotnet tool restore
dotnet restore MovieApi.slnx
dotnet docfx docs\docfx.json
dotnet docfx serve docs\_site --hostname localhost --port 8080
```

Öppna `http://localhost:8080` och avsluta servern med Ctrl+C. DocFX är ett lokalt .NET-verktyg vars version anges i `dotnet-tools.json`. Genererade filer i `docs\api` och `docs\_site` versionshanteras inte; bygg om dokumentationen efter ändringar. Swagger används fortfarande för att utforska och testa HTTP-endpoints.

### Publicering på GitHub Pages

Arbetsflödet **Publish documentation** bygger DocFX vid pull requests till `master` och publicerar automatiskt vid push till `master`. Det kan även startas manuellt på `master` via **Actions**. I repots **Settings → Pages**, välj **GitHub Actions** som källa under **Build and deployment**. När ändringarna har pushats och körningen lyckats finns dokumentationen normalt på `https://mitte76.github.io/MovieApi/`. GitHub Pages måste vara tillgängligt för repots synlighet och kontotyp. Kontrollera körningen under **Actions** om publiceringen misslyckas.

## Datamodell

En film har ett obligatoriskt premiärdatum (`releaseDate`, format `YYYY-MM-DD`), valfria detaljer, flera recensioner och kan tillhöra flera genrer. Premiärdatumet är den tidigaste premiären oavsett land och typ. Filmer och skådespelare kopplas via `MovieActor`, som har en sammansatt nyckel av filmens och skådespelarens ID samt ett valfritt rollnamn. Det innebär att en skådespelare kan ha en koppling per film.

Enligt övningens regel måste filmtitlar vara unika, även för filmer med olika premiärdatum. Vid jämförelse ignoreras skiftläge och vanliga blanksteg i början och slutet; accenter skiljs åt enligt SQL Server-kollationen `Latin1_General_100_CI_AS_SC`. Originaltiteln sparas oförändrad. Dubbletter vid POST eller PUT ger `400 ValidationProblemDetails`.

För både v1 och v2 har `releaseDate` ersatt `year` i filmers request- och responseobjekt. Klienter måste skicka det fullständiga datumet vid POST och PUT.

Filmdetaljer använder `budgetMin` och `budgetMax` i hela USD, lagrade som 64-bitars heltal. Båda är `null` eller utelämnade när budgeten är okänd; för ett exakt belopp anges samma värde i båda. För ett intervall, exempelvis 100–200 miljoner, anges `"budgetMin": 100000000, "budgetMax": 200000000`. Båda gränserna måste anges tillsammans, vara icke-negativa och ha minimum högst lika med maximum. Detta ersätter det tidigare textfältet `budget` i båda API-versionerna; klienter måste uppdateras. Okända fält i detaljobjektet, inklusive det gamla `budget`, avvisas med 400 i stället för att ignoreras.

En film med genren `Documentary` får ha högst 10 olika skådespelare och en budget vars `budgetMax` är högst 1 000 000 USD. Okänd budget tillåts. Reglerna kontrolleras vid skapande och uppdatering av filmer samt när en skådespelare läggs till. Ett genrenamn kan inte ändras till `Documentary` om någon av genrens filmer bryter mot gränserna. Felaktiga ändringar ger `400 ValidationProblemDetails`. Kontrollerna samordnas mellan API-instanser med ett transaktionslås i SQL Server.

## Endpoints

### Filmer

| Metod | Route | Beskrivning |
| --- | --- | --- |
| GET | `/api/movies` | Lista filmer; stödjer filtrering och valbar inläsning. |
| GET | `/api/movies/{id}` | Hämta en film; stödjer valbar inläsning. |
| GET | `/api/movies/{id}/details` | Hämta filmen med alla relaterade fält. Returnerar 404 om filmen saknas; `details` är null om filmen saknar detaljer. |
| GET | `/api/movies/{movieId}/reviews` | Hämta filmens recensioner; 404 om filmen saknas. |
| POST | `/api/movies/{movieId}/reviews` | Skapa en recension för filmen; filmens ID hämtas från routen. |
| POST | `/api/movies` | Skapa en film. |
| PUT | `/api/movies/{id}` | Uppdatera en film. |
| PATCH | `/api/movies/{id}` | Uppdatera enskilda film- och detaljfält med JSON Patch. |
| DELETE | `/api/movies/{id}` | Ta bort en film. |

På list- och ID-anropen kan `showDetails`, `showReviews`, `showActors`, `showRoles`, `showGenre` eller `showAll` sättas till `true`. `showActors` styr `actors` (skådespelarlistan) och `showRoles` styr `movieActors`, som innehåller rollnamn. Fält för relationer som inte begärts utelämnas. Begärda samlingar returneras som tomma listor när filmen saknar sådana relationer; `details` är null när inga detaljer finns.

PATCH använder `Content-Type: application/json-patch+json` och fungerar i både v1 och v2. Exempel på att uppdatera en film och dess detaljer samtidigt:

```json
[
  { "op": "replace", "path": "/title", "value": "Ny titel" },
  { "op": "replace", "path": "/details/language", "value": "English" }
]
```

Tillåtna sökvägar är `/title`, `/releaseDate`, `/duration`, `/details` samt `/details/budgetMin`, `/details/budgetMax`, `/details/synopsis` och `/details/language`. JSON Patch-operationerna `add`, `remove`, `replace`, `move`, `copy` och `test` stöds för dessa fält; högst 32 operationer får anges per anrop. Genre- och skådespelarkopplingar ändras inte via PATCH. Om detaljer saknas ger en sökväg till ett enskilt detaljfält ett valideringsfel; använd `add` eller `replace` på `/details` med ett komplett objekt för att skapa dem. `remove` på `/details` tar bort detaljerna.

Ändringarna valideras tillsammans, så exempelvis kan båda budgetgränserna uppdateras i samma anrop. Samma titel-, budget- och dokumentärregler som för PUT gäller. Inget sparas om en operation eller validering misslyckas. Lyckad uppdatering ger `204`, saknad film `404` och ogiltig patch eller ogiltiga värden `400` med `ValidationProblemDetails`.

Filmlistan kan även filtreras med `genre`, `year` och `actor`. `year` matchar premiärdatumets fyrsiffriga år. Genre och skådespelare jämförs med hela värdet; jämförelsens skiftlägeskänslighet beror på databasens kollation.

`GET /api/v2/movies` returnerar ett objekt med `items`, `totalItems`, `currentPage`, `pageSize` och `totalPages`. Använd exempelvis `?page=2&pageSize=10`. Standard är sida 1 och 10 filmer per sida; `pageSize` begränsas till 1–100 och `page` till minst 1. Antalet räknas efter filtrering, och en sida utanför resultatet har en tom `items`-lista. `GET /api/v1/movies` returnerar en vanlig lista utan paging. Samma versionsskillnad gäller skådespelar-, recensions- och genrelistorna: v1 returnerar en lista och v2 returnerar paginerat resultat.

Även filmens recensionslista följer denna versionsskillnad: v1 returnerar en lista och v2 ett paginerat resultat. En film utan recensioner ger en tom lista; en film som inte finns ger `404 ProblemDetails`.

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

Vid ett samtidighetsfel under uppdatering eller borttagning returneras `404 Not Found` med `ProblemDetails` om den efterfrågade resursen inte längre finns. Om resursen fortfarande finns returneras `409 Conflict` med `ProblemDetails`. Detta gäller filmer, skådespelare, genrer, recensioner och uppdatering av film–skådespelarkopplingar i båda API-versionerna. Andra ohanterade EF Core-samtidighetsfel ger också `409`. API:t använder ännu ingen versionskolumn som upptäcker alla samtidiga överskrivningar.

Fel returneras som `application/problem+json`: valideringsfel ger `400` med `ValidationProblemDetails`, saknade resurser ger `404` och affärsregel- eller samtidighetskonflikter ger `409`. API:t erbjuder JSON; en begäran med en inkompatibel `Accept`-typ får `406 Not Acceptable`.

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

För `POST /api/movies/{movieId}/reviews` skickas `rating`, `reviewerName` och `comment`; filmens ID tas från routen och behöver inte finnas i body. Lyckat skapande returnerar `201 Created` med en länk till den skapade recensionen. Saknad film ger `404 ProblemDetails`.

Betyg måste vara mellan 1 och 5. Skapande returnerar normalt `201 Created`, uppdatering och borttagning `204 No Content`, ogiltig indata `400 Bad Request` och saknade resurser `404 Not Found`.

En film får ha högst 10 recensioner, eller 5 när det gått mer än 20 år sedan premiärdatumet. Åldern jämförs med dagens datum i UTC; på själva 20-årsdagen gäller fortfarande gränsen 10. Gränsen gäller både separata recensioner och recensioner som skickas med när en film skapas. Försök att överskrida gränsen ger `400 ValidationProblemDetails`. Vid PUT uppdateras betyg, recensent och kommentar; filmkopplingen ingår inte i uppdateringen. Ett eventuellt extra `movieId` i JSON ignoreras och ändrar inte kopplingen.

Medan API:t körs kontrollerar en bakgrundstjänst antalet var tionde minut. Den tar permanent bort överskjutande recensioner och behåller de fem nyaste för filmer som passerat 20-årsdagen. Recensioner saknar skapandetid och sorteras därför efter sina databas-ID:n; högst ID räknas som nyast. Om premiärdatumet ändras så att en film blir äldre än 20 år omfattas den också av nästa kontroll. Fram till kontrollen kan befintliga överskjutande recensioner finnas kvar, men nya recensioner nekas. Ingen kontroll sker när API:t är avstängt; första kontrollen sker tio minuter efter uppstart.

## Uppgiftsstatus

Den aktuella, avbockningsbara projektchecklistan finns i [`PROJECT_TASKS.md`](PROJECT_TASKS.md). Den samlar fortsättningsövningens krav och visar vilka delar som redan finns respektive återstår.

