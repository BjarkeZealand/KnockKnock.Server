# Knock Knock Server (multithreaded)

Serveren ligger i sin egen solution (`KnockKnock.Server.sln`). Klienten ligger i en separat solution (`KnockKnockClient/KnockKnock.Client.sln`).

Kræver .NET 8 SDK eller nyere.

## Sådan køres det

```
# Serveren
cd KnockKnockServer/KnockKnock.Server
dotnet run

# Klient (start den i tre terminaler for tre samtidige klienter)
cd KnockKnockClient/KnockKnock.Client
dotnet run                      # 127.0.0.1:5000
dotnet run -- 127.0.0.1 5000    # eller angiv host og port
```

Stop serveren med Ctrl+C. Eksempel på en samtale set fra klienten:

```
SERVER: Knock! Knock!
Who's there?
SERVER: Lettuce
Lettuce who?
SERVER: Lettuce in, it's cold out here!
Forbindelsen er lukket.
```

## Protokol (til egne klienter)

- TCP, én UTF-8-kodet besked pr. linje (afsluttet med `\n`).
- Serveren sender først `Knock! Knock!`.
- Klienten svarer `Who's there?`, serveren sender navnet, klienten svarer `<navn> who?`, serveren sender pointen og lukker forbindelsen.
- Ved forkert svar sender serveren en fejlbesked på én linje og bliver i samme tilstand.
- Er serveren fuld, sender den `Sorry, the server is full. Please try again later.` og lukker forbindelsen.

## Mappestruktur

```
KnockKnock.Server/
  Program.cs, appsettings.json, KnockKnock.Server.csproj
  Options/         stærkt typede klasser for appsettings.json
  Jokes/           KnockKnockJoke, Random- og SequentialJokeSelector, JokeSelectionStrategies
    Interfaces/    IJokeSelector
  Conversation/    protokollens regler og tilstand - ingen TCP-kode
    Interfaces/    IConversation, IConversationFactory
  Networking/      KnockKnockServer (accept + tråde), ClientHandler (læs/skriv linjer), ClientSession
docs/              klassediagram.puml og tilstandsdiagram.puml
```

Diagrammerne kan vises ved at indsætte `.puml`-filerne på plantuml.com eller med PlantUML-udvidelsen til VS Code / Rider.

## Fælles data og race conditions

| Data | Delt? | Beskyttelse |
|---|---|---|
| `KnockKnockConversation` (tilstand + vittighed) | Nej - ét objekt pr. klient | Ingen nødvendig |
| `TcpClient`, reader og writer | Nej - én pr. klient | Ingen nødvendig |
| Listen af vittigheder | Ja, men læses kun efter opstart | Ingen nødvendig |
| `SequentialJokeSelector._nextIndex` | Ja | `lock` - ellers kan to klienter få samme vittighed |
| `RandomJokeSelector` | Ja | `Random.Shared` er trådsikker |
| `KnockKnockServer._sessions` (aktive klienter) | Ja - hovedtråd og klienttråde | `lock`; tjek af MaxClients og tilføjelse sker i samme lås |

## SOLID

- **SRP** - `KnockKnockServer` accepterer forbindelser, `ClientHandler` læser og skriver linjer, `KnockKnockConversation` kender reglerne, og selectorerne vælger vittigheder.
- **OCP** - en ny strategi er en ny klasse plus én linje i `JokeSelectionStrategies`; samtale- og netværkskode røres ikke.
- **LSP** - begge strategier kan bruges gennem `IJokeSelector`, uden at kalderen mærker forskel.
- **ISP** - små interfaces: `IJokeSelector` har én metode, `IConversationFactory` én, `IConversation` kun det netværkslaget skal bruge.
- **DIP** - serveren afhænger af `IConversationFactory`, factory'en af `IJokeSelector`, og indstillinger kommer via `IOptions<T>`. Kun `Program.cs` kender de konkrete klasser.

## Testscenarier

| Test | Sådan gør du |
|---|---|
| Én klient | Start server og én klient |
| Tre samtidige klienter | Start tre klienter og svar på skift i de tre terminaler |
| Forkert svar | Skriv f.eks. `hello` - serveren gentager sin replik og bliver i tilstanden |
| Klient afbryder | Luk en klient med Ctrl+C midt i en samtale - de andre fortsætter |
| Random / Sequential | Ret `JokeSelection:Strategy` i `appsettings.json` og genstart |
| Ny vittighed | Tilføj et element i `Jokes` og genstart (nemmest at se med `Sequential`) |
| Maks. klienter | Sæt `MaxClients` til 2 og start en tredje klient - den får "server is full" |
| Ugyldig konfiguration | Sæt f.eks. `Port` til 0 eller `Strategy` til `Foo` - serveren skriver fejlen og stopper |
| Server stoppes | Ctrl+C på serveren, mens klienter er forbundet - de får "Forbindelsen er lukket" |
