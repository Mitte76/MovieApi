# Projektchecklista – Movie API, Clean Architecture

Den här filen är projektets gemensamma avbockningslista för fortsättningsövningen. Bocka av en uppgift först när ändringen är implementerad och, där det är relevant, verifierad.

## Clean Architecture: namn och slutmål

Målet är att refaktorera Movie API till en Clean Architecture med tydligt separerade lager och beroenden in mot kärnan. Vi följer uppgiftens **alternativ 2**: ta bort punkterna i projektnamnen, men behåll `Movie`-prefixet och entiteten `Movie`.

| Projekt | Lager och ansvar |
| --- | --- |
| `MovieApi` (uppgiftens `Movie.API`) | Composition root och API-värd: uppstart, konfiguration, DI-registrering av AutoMapper, `IServiceManager` och övriga services, samt request pipeline/middleware. Projektet finns redan. |
| `MovieCore` (uppgiftens `Movie.Core`) | Kärna: entiteter, DTO:er samt repository- och Unit of Work-kontrakt. |
| `MovieData` (uppgiftens `Movie.Data`) | Infrastruktur: EF Core, databas, migrationer, seedning, repositories/Unit of Work och AutoMapper-profiler. |
| `MovieServiceContracts` (uppgiftens `Movie.Service.Contracts`) | Applikationsgränssnitt: servicekontrakt och `IServiceManager`. |
| `MovieServices` (uppgiftens `Movie.Services`) | Applikationslogik: implementerar servicekontrakten, använder `IUnitOfWork` och tillämpar affärsregler. |
| `MoviePresentation` (uppgiftens `Movie.Presentation`) | Presentation: controllers och HTTP-endpoints; anropar services via `IServiceManager`. |

Slutmålet är alla sex projekten. `MovieApi` motsvarar uppgiftens `Movie.API`; alternativ 2 tar bort punkten, inte API-lagrets ansvar eller `Movie`-prefixet. Uppgiften introducerar projekten stegvis: först `MovieApi`, `MovieCore` och `MovieData` (del 1–3), därefter service- och presentationslagren (del 4 och 8–9). Det är arbetsordningen i uppgiften, inte separata alternativ till Clean Architecture.

## Redan på plats i den befintliga lösningen

- [x] ASP.NET Core Web API på .NET 10 med controllers, OpenAPI och Swagger.
- [x] Entiteter, DTO:er, EF Core-kontext, SQL Server-konfiguration, migrationer och seedning.
- [x] Movie-, Actor-, Genre- och Review-endpoints med DTO:er och grundläggande validering.
- [x] `MovieActor` som kopplingstabell med roll, sammansatt nyckel och endpoints för att skapa koppling och ändra roll.
- [x] Befintlig kontroll som avvisar en redan existerande film–skådespelarkoppling.
- [x] Separata create/update-DTO:er används för Actor och Review.
- [x] Genrer finns som egen tabell och används av filmer.

> Dessa punkter beskriver nuläget, inte att Clean Architecture eller alla nya krav redan är klara. Genre-relationen är många-till-många. Beslutet är att en film får ha noll eller flera genrer, till skillnad från PDF:ens krav på en genre per film.

## 1. Projektstruktur och lagergränser

### Grundprojekt

- [x] Behåll `MovieApi` som API-värd.
- [x] Lägg till `MovieCore` i solutionen.
- [x] Lägg till `MovieData` i solutionen.
- [x] Lägg till referensen `MovieApi` → `MovieData`.
- [x] Lägg till referensen `MovieData` → `MovieCore`.

### Flytt till MovieCore

- [x] Flytta modellerna till `MovieCore`.
- [x] Flytta DTO:erna till `MovieCore`.
- [x] Uppdatera modellernas och DTO:ernas namespaces.

### Flytt till MovieData

- [x] Flytta `MovieApiContext` till `MovieData`.
- [x] Flytta seedningsfilen till `MovieData`.
- [x] Lägg till EF Core SQL Server-paketet i `MovieData`.
- [x] Uppdatera seedningsfilens namespace och berörda referenser.
- [x] Flytta migrationerna till `MovieData`.
- [x] Uppdatera migrationernas namespaces till `MovieData.Migrations`.
- [x] Återskapa databasen från tomt läge med migrationerna efter flytten.
- [x] Kontrollera migrationshistoriken och uppgradering av en befintlig databas efter flytten.
- [x] Se över återstående paket och konfiguration efter flytten.
- [x] Bygg lösningen och verifiera att grundstrukturen fungerar.

### Övriga projekt och beroenden

- [x] Lägg till `MovieServiceContracts` i solutionen.
- [x] Lägg till `MovieServices` i solutionen.
- [x] Lägg till `MoviePresentation` i solutionen.
- [x] Lägg till de projektreferenser som servicekontrakten behöver.
- [x] Lägg till referenser från `MovieServices` till `MovieCore` och `MovieServiceContracts`.
- [x] Lägg till de projektreferenser som `MoviePresentation` behöver.
- [x] Lägg till de referenser `MovieApi` behöver för att koppla ihop implementationerna.
- [x] Kontrollera att `MovieCore` inte beror på presentation, services eller databasimplementationer.
- [x] Flytta controllers från `MovieApi` till `MoviePresentation`.
- [x] Kontrollera att `MovieApi` ansvarar för uppstart, konfiguration och middleware.
- [x] Verifiera att hela API:t fungerar efter refaktoreringen.

## 2. Repository- och Unit of Work-lager

### MovieRepository

- [x] Skapa `IMovieRepository` i `MovieCore` med de inledande metodsignaturerna.
- [x] Skapa `MovieRepository` i `MovieData` och injicera EF Core-kontexten.
- [x] Implementera `GetAllAsync`.
- [x] Implementera `GetAsync`.
- [x] Implementera `AnyAsync`.
- [x] Implementera `Add`.
- [x] Implementera `Update`.
- [x] Implementera `Remove`.
- [x] Lägg till stöd för filtrering och valbar inläsning av relationer.
- [x] Lägg till stöd för paging i v2.

### Övriga repositories

- [x] Skapa kontrakt och implementation för skådespelare.
- [x] Skapa kontrakt och implementation för recensioner.
- [x] Skapa kontrakt och implementation för genrer.
- [ ] Skapa eventuella ytterligare repositories som services behöver.
- [ ] Lägg till tester för repositorybeteende där det tillför värde.

### Unit of Work

- [x] Skapa `IUnitOfWork` med `Movies` och `CompleteAsync()`.
- [x] Implementera `UnitOfWork` i `MovieData` för filmrepositoryt.
- [x] Registrera Unit of Work med `AddScoped` i `MovieApi`.
- [x] Lägg till Actor-, Genre- och Review-repositories i Unit of Work.
- [ ] Lägg till övriga repositories i Unit of Work efter behov.
- [ ] Registrera eventuella repositories som behöver DI-registrering.
- [ ] Lägg till tester för Unit of Work där det tillför värde.

### Flytta databasåtkomst från controllers

- [x] Flytta filmcontrollerns (`MoviesController`) databasfrågor och ändringar till repositories/Unit of Work.
- [x] Flytta skådespelarcontrollerns (`ActorsController`) databasfrågor och ändringar till repositories/Unit of Work.
- [x] Flytta recensionscontrollerns (`ReviewsController`) databasfrågor och ändringar till repositories/Unit of Work.
- [x] Flytta genrecontrollerns (`GenresController`) databasfrågor och ändringar till repositories/Unit of Work.
- [ ] Verifiera att API:ts befintliga beteende fungerar efter flytten.

## 3. Servicekontrakt, affärslogik och presentation

### Kontrakt och services

- [x] Skapa servicegränssnitt för filmer.
- [x] Skapa servicegränssnitt för skådespelare.
- [x] Skapa servicegränssnitt för recensioner.
- [x] Skapa servicegränssnitt för genrer och eventuella övriga resurser.
- [x] Skapa `IServiceManager` med serviceegenskaper.
- [x] Implementera service för filmer med `IUnitOfWork`.
- [x] Implementera service för skådespelare med `IUnitOfWork`.
- [x] Implementera service för recensioner med `IUnitOfWork`.
- [x] Implementera service för genrer och eventuella övriga resurser.
- [x] Implementera `ServiceManager`.
- [ ] Flytta affärsregler och validering till servicelagret.
- [x] Flytta eller implementera mappning mellan entiteter och DTO:er.

### Controllers och DI

- [x] Uppdatera filmcontrollrarna (v1 och v2) så att alla endpoints använder `IServiceManager`.
- [x] Uppdatera skådespelarcontrollrarna (v1 och v2) att använda `IServiceManager`.
- [x] Uppdatera recensionscontrollrarna (v1 och v2) att använda `IServiceManager`.
- [x] Uppdatera genrecontrollrarna (v1 och v2) att använda `IServiceManager`.
- [x] Kontrollera att inga controllers använder `DbContext`, repositories, `IUnitOfWork` eller AutoMapper.
- [x] Registrera `IServiceManager` och services i `MovieApi`.
- [ ] Registrera eventuell AutoMapper-konfiguration i `MovieApi`.
- [x] Verifiera befintliga routes och beteenden efter flytten, utom där uppgiften uttryckligen ändrar dem.

## 4. Paging och metadata

### Parametrar och resultat

- [x] Skapa ett pagingobjekt med `page` (standard `1`) och `pageSize` (standard `10`).
- [x] Begränsa `pageSize` till högst `100`.
- [x] Skapa en generisk `PagedResult<T>` eller motsvarande.
- [x] Returnera `totalItems`, `currentPage`, `totalPages` och `pageSize` i body eller header.

### Endpoints och verifiering

- [x] Lägg till paging på filmlistan.
- [x] Lägg till paging på skådespelarlistan.
- [x] Lägg till paging på recensionslistan.
- [x] Lägg till paging på genrelistan och eventuella andra listendpoints.
- [x] Använd `[FromQuery]` för pagingobjektet i controllers.
- [x] Lägg till tester för standardvärden och maxgräns.
- [x] Lägg till tester för sidindelning och metadata, inklusive tomma resultat och sista sidan.

## 5. Genrekrav och filmdata

Beslut: behåll många-till-många och tillåt filmer utan genre. När en genre tas bort ska filmerna finnas kvar. Testa detta beteende. Angivna genre-ID:n ska fortfarande vara giltiga.

Följande punkter om en ny en-till-många-relation och obligatorisk genre är ursprungliga krav från PDF:en, men ingår inte i den beslutade lösningen. De lämnas omarkerade för spårbarhet och räknas fortfarande som öppna i sammanfattningen.

### Modell och data

- [ ] Ändra relationen så att varje film har en genre och varje genre kan ha många filmer.
- [ ] Skapa en migration för genreändringen.
- [ ] Granska migrationen och hur befintliga film–genrekopplingar påverkas.
- [ ] Uppdatera databasen med migrationen.
- [ ] Lägg till `Documentary` i seeddata.

### API och verifiering

- [ ] Uppdatera DTO:er och mappning för den nya genrerelationen.
- [ ] Uppdatera repositories och services för den nya genrerelationen.
- [ ] Uppdatera endpoints och filtrering för den nya genrerelationen.
- [ ] Kräv en befintlig genre när en film skapas.
- [ ] Returnera ett användbart `ProblemDetails`-fel när angiven genre saknas.
- [ ] Testa skapande med en befintlig genre.
- [ ] Testa fel när angiven genre saknas.

## 6. Affärsregler

### Recensioner och skådespelare

- [ ] Begränsa en film till högst 10 recensioner.
- [ ] Bestäm hur en films ålder räknas.
- [ ] Begränsa filmer äldre än 20 år till högst 5 recensioner.
- [x] Avvisa att samma skådespelare kopplas till samma film mer än en gång i befintliga API:t.
- [ ] Bevara skyddet mot dubbla film–skådespelarkopplingar efter refaktoreringen och vid parallella anrop.

### Budget, dokumentärer och titlar

- [ ] Ändra budget till ett format som kan valideras numeriskt.
- [ ] Avvisa negativa budgetvärden.
- [ ] Avvisa dokumentärer med fler än 10 skådespelare.
- [ ] Avvisa dokumentärer med en budget över 1 000 000.
- [ ] Säkerställ att filmtitlar är unika.
- [ ] Lägg till databasskydd för unika titlar där det är lämpligt.

### Verifiering

- [ ] Skapa och granska nödvändiga EF Core-migrationer för affärsreglerna.
- [ ] Uppdatera databasen med nödvändiga migrationer.
- [ ] Testa recensionsgränser och filmens ålder vid gränsvärdet.
- [ ] Testa dubbla film–skådespelarkopplingar.
- [ ] Testa negativa budgetar och dokumentärernas gränsvärden.
- [ ] Testa unika filmtitlar.

## 7. PATCH för film och detaljer

### Implementation

- [ ] Konfigurera stöd för JSON Patch.
- [ ] Lägg till en endpoint med `JsonPatchDocument` för film och `MovieDetails` i samma request.
- [ ] Validera patchdokumentet och den resulterande modellen.
- [ ] Tillämpa affärsreglerna vid PATCH.
- [ ] Returnera korrekta statuskoder vid lyckad uppdatering och fel.

### Tester

- [ ] Testa partiell uppdatering av filmfält.
- [ ] Testa partiell uppdatering av detaljfält.
- [ ] Testa uppdatering av film och detaljer i samma request.
- [ ] Testa saknad film och ogiltiga patchdokument.

## 8. Felhantering och HTTP-resultat

- [x] Välj en konsekvent felmodell, exempelvis service-resultat eller middleware.
- [x] Implementera mappning av fel till HTTP-svar.
- [x] Returnera `ProblemDetails` med begriplig information vid validerings- och affärsregelproblem.
- [x] Använd lämpliga statuskoder, inklusive `400`, `404` och `406` där det är relevant.
- [x] Testa felmappning och `ProblemDetails`-format.
- [x] Hantera och testa samtidighetsfel för PUT och DELETE i v1 och v2 samt uppdatering av film–skådespelarkopplingar.
- [ ] Utred versionskolumn eller motsvarande skydd mot samtidiga överskrivningar.

## 9. Behåll och slutför befintliga API-beteenden

### Skådespelare och filmer

- [x] Lägg till `includeMovies` på `GET /api/actors/{id}`; utelämna fältet när flaggan är av och returnera en lista när den är på.
- [x] Säkerställ att filmens include-flaggor styr relationsfälten på listendpointen.
- [x] Säkerställ att filmens include-flaggor styr relationsfälten på ID-endpointen.
- [x] Utelämna ej begärda relationsfält och returnera `[]` för begärda samlingar utan data.
- [x] Säkerställ att `GET /api/movies/{id}/details` returnerar alla sina relaterade fält.
- [x] Testa include-flaggor och tomma listor.
- [x] Testa detaljendpointens relaterade fält.

### Recensioner

- [ ] Lägg till `GET /api/movies/{movieId}/reviews`.
- [ ] Lägg till `POST /api/movies/{movieId}/reviews` med filmens ID från routen.
- [ ] Bestäm om en recension får flyttas till en annan film vid uppdatering.
- [ ] Tillämpa beslutet konsekvent i service och API.
- [ ] Testa filmbundna recensionsendpoints.

## 10. Tester, dokumentation och slutkontroll

### Tester

- [x] Skapa testprojektet `MovieApiTests` med xUnit v3.
- [x] Koppla testprojektet till solutionen och referera till `MovieApi`.
- [x] Implementera minst tre enhetstester för servicelagret.
- [ ] Testa paging, genrekrav, affärsregler, PATCH och felhantering utöver minimikravet.
- [x] Lägg till och kör ett integrationstest för lyckad PUT av film; verifiera 204 och att värdena sparas via GET.
- [x] Lägg till och kör Actor-integrationstester för GET med/utan `includeMovies`, POST, PUT och DELETE.
- [x] Testa genre-endpoints och valideringssvar via HTTP i v1 och v2.
- [ ] Kör relevanta tester för övriga ändringar.

### Dokumentation och kontroll

- [x] Uppdatera README med projektstruktur och beroenderiktning.
- [ ] Uppdatera README med konfiguration och migrationsflöde.
- [x] Uppdatera README med pagingformat och aktuella endpoints.
- [x] Aktivera `GenerateDocumentationFile` i MovieCore, MovieData och MovieApi.
- [ ] Skriv XML-kommentarer (`summary`, `param`, `returns`, `inheritdoc`) på publika interfaces, modeller, DTO:er och controllers.
- [ ] Låt Swagger läsa XML-kommentarerna (`IncludeXmlComments`).
- [ ] Installera och konfigurera DocFX (`docfx.json`) och generera dokumentationen.
- [ ] Bygg hela solutionen.
- [ ] Starta API:t och kontrollera Swagger.
- [ ] Kontrollera representativa lyckade och felaktiga requests.
- [ ] Reflektera över skillnaderna mot tidigare övningar.
- [ ] Reflektera över fördelarna med flerlagerarkitektur.
- [ ] Reflektera över hur arkitekturen kan användas i ett riktigt projekt.

## 11. Versionshantering av API:et

### Konfiguration och endpoints

- [x] Bestäm hur API-version anges: URL-segment.
- [x] Ange standardversion 1.0 i konfigurationen.
- [ ] Verifiera och dokumentera hur anrop utan versionssegment hanteras.
- [x] Konfigurera API-versionshantering i `MovieApi`.
- [x] Ange versioner för befintliga endpoints (v1 och v2 finns).
- [x] Kontrollera versionsrouten med ett anrop till v1-endpointen.
- [x] Konfigurera Swagger så att tillgängliga versioner visas tydligt.

### Verifiering och dokumentation

- [x] Testa anrop med en version som stöds.
- [ ] Testa anrop utan version och med en version som inte stöds.
- [ ] Testa att Swagger/OpenAPI visar rätt endpoints för varje version.
- [x] Dokumentera hur klienter anger API-version i README.

## Valfria utökningar

- [ ] Lägg till en bakgrundstjänst som periodiskt tar bort recensioner utöver gränsen när filmer passerar 20-årsgränsen.
- [ ] Lägg till fler affärsregler eller rapport-/statistikendpoints.
- [x] Lägg till integrationstest med SQL Server LocalDB och API-testserver (PUT-film).

## Sammanfattning

- Klara tasks: **118**
- Ej klara tasks: **68**
- Totalt: **186**

Uppdatera siffrorna när checklistans status ändras.
