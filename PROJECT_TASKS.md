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

> Dessa punkter beskriver nuläget, inte att Clean Architecture eller alla nya krav redan är klara. Exempelvis är genre-relationen i nuläget många-till-många, medan fortsättningsuppgiften kräver en genre per film.

## 1. Projektstruktur och lagergränser

### Grundstruktur – uppgiftens del 1–3

- [x] Behåll `MovieApi` som API-värd och lägg till `MovieCore` och `MovieData` i solutionen.
- [x] Lägg till projektreferenserna `MovieApi` → `MovieData` → `MovieCore` enligt uppgiftens första arkitektursteg.
- [x] Flytta entiteter och DTO:er från `MovieApi` till `MovieCore` och uppdatera deras namespaces.
- [ ] Skapa repository- och Unit of Work-kontrakt i `MovieCore` enligt avsnitt 2.
- [ ] Flytta databaslogik, EF Core-kontext, migrationer och seedning från `MovieApi` till `MovieData`.
- [ ] Uppdatera återstående namespaces, paket och konfiguration; bygg och verifiera att grundstrukturen fungerar.

### Full Clean Architecture – uppgiftens del 4 och 8–9

- [ ] Lägg till `MovieServiceContracts`, `MovieServices` och `MoviePresentation` i samma solution.
- [ ] Flytta controllers från `MovieApi` till `MoviePresentation`.
- [ ] Uppdatera projektreferenser så att `MovieData` implementerar datakontrakten i `MovieCore`; `MovieServices` använder `MovieCore` och `MovieServiceContracts`; `MoviePresentation` använder `MovieServiceContracts`; och `MovieApi` refererar till implementations-/värdprojekten som behövs för att koppla ihop API:t via DI.
- [ ] Säkerställ att beroenden inte går från kärnan in mot presentation, services eller databasimplementationer.
- [ ] Säkerställ att controllers enbart använder `IServiceManager` och saknar referenser till `DbContext`, Unit of Work och AutoMapper.
- [ ] Registrera i `MovieApi` DI-tjänsterna, AutoMapper-profilerna och bindningen `IServiceManager` → `ServiceManager` samt övriga implementationer.
- [ ] Håll `MovieApi` ansvarigt för uppstart, konfiguration och request pipeline/middleware; håll affärslogiken i services och HTTP-endpoints i Presentation.
- [ ] Verifiera att hela API:t fungerar efter refaktoreringen.

## 2. Repository- och Unit of Work-lager

- [ ] Skapa `IMovieRepository` i `MovieCore` med hämtning, kontroll av existens, skapa, uppdatera och ta bort.
- [ ] Implementera `MovieRepository` i `MovieData` med EF Core-kontexten.
- [ ] Skapa repositorykontrakt och implementationer för de entiteter som services behöver, minst filmer, skådespelare, recensioner och genrer.
- [ ] Utöka repositorymetoderna för filtrering, relationer och paging utan att flytta HTTP-ansvar dit.
- [ ] Skapa `IUnitOfWork` i `MovieCore` med relevanta repositories och `CompleteAsync()`.
- [ ] Implementera `UnitOfWork` i `MovieData`, delad per request via `AddScoped`.
- [ ] Registrera repositories och Unit of Work i dependency injection.
- [ ] Lägg till tester för repository-/Unit of Work-beteende där det tillför värde.

## 3. Servicekontrakt, affärslogik och presentation

- [ ] Skapa servicegränssnitt i `MovieServiceContracts` för de resurser som API:t exponerar.
- [ ] Skapa `IServiceManager` med serviceegenskaper.
- [ ] Implementera services och `ServiceManager` i `MovieServices`; använd `IUnitOfWork` i stället för direkt databasåtkomst.
- [ ] Flytta affärsregler och validering till servicelagret och mappa resultat till/från DTO:er där.
- [ ] Uppdatera controllers i `MoviePresentation` så att de endast anropar services via servicekontrakten.
- [ ] Säkerställ att controllers inte refererar till `DbContext`, repositories, `IUnitOfWork` eller AutoMapper.
- [ ] Registrera services, service manager och övriga implementationer i `MovieApi`.
- [ ] Behåll befintliga routes och fungerande beteenden vid flytten, om inte en uppgiftsregel uttryckligen ändrar dem.

## 4. Paging och metadata

- [ ] Skapa ett queryobjekt för paging med `page` (standard `1`) och `pageSize` (standard `10`).
- [ ] Sätt maximal sidstorlek till `100`; begränsa begäran om större sidstorlek till `100`.
- [ ] Använd `[FromQuery]` för pagingobjektet och tillämpa paging på alla endpoints som returnerar listor.
- [ ] Skapa en generisk `PagedResult<T>` eller motsvarande med `items`, `totalItems`, `currentPage`, `totalPages` och `pageSize`.
- [ ] Returnera korrekt metadata även för tomma resultat och sista sidan.
- [ ] Lägg till tester för standardvärden, maxgräns, sidindelning, tomma resultat och metadata.

## 5. Genrekrav och filmdata

- [ ] Ändra modellen från nuvarande många-till-många så att en film tillhör en befintlig genre och en genre kan ha många filmer.
- [ ] Uppdatera entiteter, DTO:er, mapping, repositories, services, endpoints och genre-/skådespelar-/filtreringsfrågor för den nya relationen.
- [ ] Lägg seeddata för flera genrer, där `Documentary` är obligatorisk.
- [ ] Säkerställ att skapa film knyter filmen till en befintlig genre.
- [ ] Returnera ett användbart `ProblemDetails`-fel när angiven genre saknas.
- [ ] Skapa och granska migrationen för genreändringen; verifiera befintliga data och uppdatera databasen.
- [ ] Lägg till tester för koppling till befintlig genre och fel när genren saknas.

## 6. Affärsregler

- [ ] Begränsa en film till högst 10 recensioner.
- [ ] Begränsa filmer äldre än 20 år till högst 5 recensioner och bestäm/testa hur filmens ålder räknas.
- [x] Avvisa att samma skådespelare kopplas till samma film mer än en gång (finns redan i API:t; behåll regeln efter refaktoreringen).
- [ ] Säkerställ samma skydd även på databas-/servicevägen så att parallella eller alternativa anrop inte kan skapa dubbletter.
- [ ] Ändra budget till ett format som kan valideras numeriskt och avvisa negativa värden.
- [ ] För `Documentary`: avvisa filmer med fler än 10 skådespelare.
- [ ] För `Documentary`: avvisa budget över 1 000 000.
- [ ] Säkerställ att filmtitlar är unika, inklusive skydd i databasen där det är lämpligt.
- [ ] Lägg till service- och API-tester för gränsvärden, lyckade fall och avvisade fall för reglerna ovan.
- [ ] Skapa och granska nödvändiga EF Core-migrationer och uppdatera databasen.

## 7. PATCH för film och detaljer

- [ ] Lägg till en partiell uppdateringsendpoint för en film och dess `MovieDetails` i samma request.
- [ ] Implementera endpointen med `JsonPatchDocument` enligt uppgiften och kompatibel JSON Patch-konfiguration.
- [ ] Validera patchdokument och den resulterande modellen; skydda affärsreglerna även för PATCH.
- [ ] Returnera korrekta fel/statuskoder för saknad film, ogiltig patch och lyckad uppdatering.
- [ ] Lägg till tester för patch av filmfält, detaljfält, saknad resurs och ogiltig patch.

## 8. Felhantering och HTTP-resultat

- [ ] Bestäm och implementera en konsekvent felmodell, exempelvis service-resultat plus middleware/filter.
- [ ] Returnera `ProblemDetails` för validerings- och affärsregelproblem med begriplig information.
- [ ] Bevara lämpliga statuskoder, minst `400`, `404` och `406` där det är relevant.
- [ ] Mappa service-/datakerrosfel till HTTP-svar utan att låta controllers bero på `ControllerBase`-hjälpmetoder för affärslogik.
- [ ] Lägg till tester för felmappning och ProblemDetails-format.

## 9. Behåll och slutför befintliga API-beteenden

- [ ] Lägg till `includeMovies` på `GET /api/actors/{id}`; utan flaggan ska fältet utelämnas och med flaggan returneras även en tom lista.
- [ ] Säkerställ att `showDetails`, `showReviews`, `showActors`, `showRoles`, `showGenre` och `showAll` styr vilka fält som returneras i filmens list- och ID-endpoints.
- [ ] Utelämna ej begärda relationsfält i JSON och returnera `[]` för begärda samlingar utan data.
- [ ] Säkerställ att `GET /api/movies/{id}/details` alltid returnerar alla sina relaterade fält.
- [ ] Lägg till `GET /api/movies/{movieId}/reviews`.
- [ ] Lägg till `POST /api/movies/{movieId}/reviews` där filmens ID kommer från routen, inte request-body.
- [ ] Bestäm uttryckligen om en befintlig recension får flyttas till en annan film vid uppdatering och tillämpa samma beslut genom service och API.
- [ ] Lägg till tester för include-flaggor, tomma listor, detaljendpoint och filmbundna recensioner.

## 10. Tester, dokumentation och slutkontroll

- [ ] Skapa ett testprojekt och koppla det till solutionen.
- [ ] Implementera minst tre enhetstester för servicelagret.
- [ ] Testa paging, genrekrav, affärsregler, PATCH och felhantering utöver minimikravet.
- [ ] Uppdatera README med projektstruktur, beroenderiktning, konfiguration, migrationsflöde, pagingformat och aktuella endpoints.
- [ ] Bygg hela solutionen och kör relevanta tester.
- [ ] Starta API:t och kontrollera Swagger samt representativa lyckade och felaktiga requests.
- [ ] Skriv en kort reflektion: hur arkitekturen skiljer sig från tidigare, dess fördelar och användning i riktiga projekt.

## Valfria utökningar

- [ ] Lägg till en bakgrundstjänst som periodiskt tar bort recensioner utöver gränsen när filmer passerar 20-årsgränsen.
- [ ] Lägg till fler affärsregler eller rapport-/statistikendpoints.
- [ ] Lägg till integrationstester med riktig testdatabas och API-testserver.
