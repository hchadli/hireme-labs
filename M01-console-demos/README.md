# Démos — M01 « .NET — les fondamentaux »

Une démo par slide de code du deck M01. Chaque démo a un code qui ne change jamais, de `D01` à `D31` (le code D12 n'est pas dans ce dépôt) (le code D30 n'est plus utilisé) : c'est le début du nom de son dossier, et c'est l'étiquette « démo D17 » affichée en bas à droite des slides qu'elle prouve. Chaque démo se lance avec **une commande** et écrit elle-même la preuve : pas de second terminal, pas de `curl`, pas de base à préparer.

## Lancer une démo

```bash
cd M01-console-demos/D20-check-constraint
dotnet run
```

Il faut :

- le SDK **.NET 10** pour toutes les démos ;
- **LocalDB** (installé avec Visual Studio) pour les démos D02, D20, D21, D23, D27, D29 et D31. Chacune crée sa propre base `HireMe_Dnn` et la recrée à chaque lancement : votre base `HireMe` n'est jamais touchée ;
- **Git** pour la démo D25.

Le fichier `nuget.config` limite la restauration à nuget.org : aucune démo ne demande d'identifiants.

## Les démos

| Code | Ce que la démo montre | Dossier | Commande |
|---|---|---|---|
| D01 | SDK, framework, NuGet : d'où vient le code que vous n'avez pas écrit | `D01-sdk-framework-nuget` | `dotnet run` |
| D02 | L'endpoint qui fait tout répond 201 ; quand l'e-mail échoue, la mission est quand même enregistrée | `D02-does-everything-endpoint` | `dotnet run` |
| D03 | Les cinq lettres de SOLID | `D03-solid` | `dotnet run` |
| D04 | `record` avec une garde | `D04-record-guard` | `dotnet run` |
| D05 | `class` ou `record` | `D05-class-vs-record` | `dotnet run` |
| D06 | Constructeur classique ou primaire | `D06-primary-constructor` | `dotnet run` |
| D07 | Expression `switch` | `D07-switch-expression` | `dotnet run` |
| D08 | LINQ | `D08-linq` | `dotnet run` |
| D09 | `.Result` ou `await` | `D09-result-vs-await` | `dotnet run` |
| D10 | Le conteneur et l'injection de dépendances | `D10-di-container` | `dotnet run` |
| D11 | Trois durées de vie | `D11-lifetimes` | `dotnet run` |
| D13 | La configuration en couches ; l'environnement vient de l'hébergeur | `D13-config-layers` | `dotnet run`, puis `dotnet run --no-launch-profile` |
| D14 | Un log avec un modèle garde ses champs | `D14-structured-logging` | `dotnet run` |
| D15 | Une requête traverse des couches, à l'aller et au retour | `D15-request-pipeline` | `dotnet run` |
| D16 | L'ordre des middlewares | `D16-middleware-order` | `dotnet run` |
| D17 | Routes, verbes et codes HTTP | `D17-routes` | `dotnet run` |
| D18 | 500 vide sans validateur, 400 lisible avec | `D18-validation` | `dotnet run` |
| D19 | Trois réglages : CORS (avec le dessin de l'échange), rate limiting, health check | `D19-three-guards` | `dotnet run` |
| D20 | EF Core écrit le schéma ; la base accepte une note de 7 ; la contrainte la refuse | `D20-check-constraint` | `dotnet run` |
| D21 | `IQueryable` ou `IEnumerable`, N+1, projection, concurrence | `D21-query-lab` | `dotnet run` |
| D22 | Une exception donne 500, un `Result` donne 409 | `D22-result-pattern` | `dotnet run` |
| D23 | Le rangement par fonctionnalité ; un test automatique | `D23-feature-folders-and-tests` | `dotnet test` |
| D24 | Un travail de fond ; un appel extérieur qui abandonne après 30 s | `D24-background-and-timeout` | `dotnet run` (attend 30 s) |
| D25 | Git garde le mot de passe supprimé | `D25-secret-in-git-history` | `dotnet run` |
| D26 | Même clé, une source par environnement | `D26-secrets-by-environment` | trois commandes, voir plus bas |
| D27 | La pagination ; le numéro de suivi et la métrique d'une requête | `D27-paging-and-telemetry` | `dotnet run` |
| D28 | Deux façons de valider : la validation intégrée de .NET 10, et FluentValidation pour une règle métier | `D28-builtin-validation` | `dotnet run` |
| D29 | Un filtre de requête nommé : une mission marquée supprimée ne réapparaît dans aucune requête | `D29-named-query-filter` | `dotnet run` |
| D31 | La même requête avec EF Core, puis avec Dapper ; la vitesse de lecture, avec et sans `AsNoTracking()` | `D31-ef-core-or-dapper` | `dotnet run` |

Les labs que les étudiants font eux-mêmes sont à côté : `M01-solid-refactor`, `M01-money-lab`, `M01-environment-lab` et `M01-captive-dependency`.

Sur les slides du cours, l'étiquette « démo D17 » en bas à droite indique la démo à lancer. Les codes ne suivent pas forcément l'ordre des slides : une démo ajoutée plus tard prend le code suivant.

## Ce que vous devez voir

### D01-sdk-framework-nuget

Trois mots pour « du code que vous n'avez pas écrit ». Le programme lit son propre fichier de projet, demande à la commande `dotnet` ce qui est installé, puis montre où se trouvent trois morceaux de code sur le disque. Les versions affichées sont celles de votre machine. Dans le terminal, la sortie est en couleur (Spectre.Console).

```text
── 1. What this project asks for, in sdkframeworknuget.csproj ──────────────────
╭───────────┬─────────────────────────┬─────────────────────────╮
│ Word      │ In the .csproj          │ Meaning                 │
├───────────┼─────────────────────────┼─────────────────────────┤
│ SDK       │ Sdk="Microsoft.NET.Sdk" │ the tools that build it │
│ Framework │ TargetFramework net10.0 │ code shipped with .NET  │
│ NuGet     │ FluentValidation 12.1.1 │ extra code, downloaded  │
│ NuGet     │ Spectre.Console 0.57.2  │ extra code, downloaded  │
╰───────────┴─────────────────────────┴─────────────────────────╯

── 2. What is on this machine ──────────────────────────────────────────────────
.NET on this PC
├── SDK the kitchen: the tools (dotnet --list-sdks)
│   ├── 8.0.419
│   ├── 10.0.102
│   └── 10.0.403  <-- builds this project
├── Frameworks the cupboard: shipped with .NET (dotnet --list-runtimes)
│   ├── Microsoft.AspNetCore.App  the web: ASP.NET Core
│   │   ├── 10.0.2
│   │   ├── 10.0.14
│   │   └── and 4 older version(s)
│   ├── Microsoft.NETCore.App  the base: lists, files, dates, text
│   │   ├── 10.0.2
│   │   ├── 10.0.14  <-- this program is running on it
│   │   └── and 6 older version(s)
│   └── Microsoft.WindowsDesktop.App  Windows desktop windows
│       ├── 10.0.2
│       ├── 10.0.14
│       └── and 5 older version(s)
└── NuGet the shop: chosen by this project, one line each
    ├── FluentValidation 12.1.1
    └── Spectre.Console 0.57.2

── 3. Proof: where three pieces of code live on disk ───────────────────────────
   SDK        the C# compiler
  C:\Program Files\dotnet\sdk\10.0.403\Roslyn\bincore\csc.dll
   Framework  Console.WriteLine
  C:\Program 
Files\dotnet\shared\Microsoft.NETCore.App\10.0.14\System.Console.dll
   NuGet      AbstractValidator
  bin\Debug\net10.0\FluentValidation.dll   (in this project)
The SDK and the framework are in the dotnet folder: installed once, shared.
The NuGet package was copied into this project: it belongs to it alone.
```

Le SDK et le framework sont dans le dossier d'installation de .NET, partagés par tous vos projets. Le paquet NuGet, lui, a été copié dans le dossier de ce projet.

### D04-record-guard

```text
same values, equal: True
-5: ArgumentOutOfRangeException: Amount must be positive (Parameter 'Amount')
0: ArgumentOutOfRangeException: Amount must be positive (Parameter 'Amount')
```

### D05-class-vs-record

```text
class  == : False
class  text: MoneyClass
record == : True
record text: Money { Currency = EUR, Amount = 120 }
record with: Money { Currency = USD, Amount = 120 }
original unchanged: Money { Currency = EUR, Amount = 120 }
a record is a class: True
```

### D06-primary-constructor

```text
classic: smtp
primary: smtp
primary after reassigning its parameter: changed
class parameter is a property: False
record parameter is a property: True
```

### D07-switch-expression

```text
Draft + publish: Open
Open + sign: InProgress
InProgress + accept: Completed
Open + cancel: Cancelled
Completed + cancel: InvalidOperationException: Cannot cancel a Completed mission
```

### D08-linq

```text
open: Build landing page, Translate product brochure
```

### D09-result-vs-await

La même API lancée deux fois : avec `.Result`, puis avec `await`. Le programme envoie lui-même une requête seule, puis 50 en même temps, puis 50 qui abandonnent après 100 ms. L'appel de change met 500 ms à chaque fois. La démo dure environ 15 secondes ; les temps changent selon la machine.

```text
── VERSION 1: .Result blocks a thread while it waits ────────────────
   POST /v1/missions/42/publish x 1 concurrent
   ok 1/1  fastest 519 ms  median 519 ms  slowest 519 ms  total 532 ms
   POST /v1/missions/42/publish x 50 concurrent
   ok 50/50  fastest 661 ms  median 877 ms  slowest 1179 ms  total 1182 ms
   50 callers give up after 100 ms
   rate calls the server finished anyway: 50

── VERSION 2: await gives the thread back ───────────────────────────
   POST /v1/missions/42/publish x 1 concurrent
   ok 1/1  fastest 497 ms  median 497 ms  slowest 497 ms  total 498 ms
   POST /v1/missions/42/publish x 50 concurrent
   ok 50/50  fastest 512 ms  median 512 ms  slowest 514 ms  total 515 ms
   50 callers give up after 100 ms
   rate calls the server finished anyway: 0
```

À un seul appel, les deux versions se valent. À cinquante, `.Result` fait la file et `await` reste à environ 500 ms. Quand les appelants abandonnent, `.Result` termine quand même les 50 appels de change pour personne ; avec `await` et le `CancellationToken`, aucun.

### D10-di-container

Chaque constructeur écrit une ligne : vous voyez qui est fabriqué, quand, et dans quel ordre.

```text
1. registered 3 recipes, nothing built yet
2. first request asks for a MissionNotifier
   new MissionStore
   new ConsoleEmailSender
   MissionNotifier received both, now it works
   email to client1@acme.example: Mission published
3. second request asks for a MissionNotifier
   new MissionStore
   MissionNotifier received both, now it works
   email to client2@acme.example: Mission published
4. same request, without the IEmailSender line
   InvalidOperationException: Unable to resolve service for type 'IEmailSender' while attempting to activate 'MissionNotifier'.
5. one line changed: FakeEmailSender instead of ConsoleEmailSender
   new MissionStore
   new FakeEmailSender
   MissionNotifier received both, now it works
   fake: nothing sent to client1@acme.example
```

À l'étape 1, rien n'est fabriqué : enregistrer, c'est noter une recette. À l'étape 3, `ConsoleEmailSender` n'est pas refabriqué : c'est un singleton, alors que `MissionStore` est refait à chaque requête (les durées de vie sont la démo D11).

Cette démo n'a ni base de données ni serveur web : `MissionStore` remplace `HireMeDbContext`, et un « scope » joue le rôle d'une requête HTTP. La vraie API est dans `M01-captive-dependency`.

### D02-does-everything-endpoint

Il faut LocalDB. Le programme lance l'API, l'appelle deux fois, puis lit la table.

```text
1. the mail folder exists: POST /v1/missions
   HTTP/1.1 201 Created
   {"id":1,"title":"Build landing page","budget":2500,"status":"Open"}
2. the mail folder is gone (the mail server is down): POST /v1/missions
   HTTP/1.1 500 Internal Server Error
   System.Net.Mail.SmtpException: Failure sending mail.
3. what the table holds now: SELECT Id, Title, Budget, Status FROM Missions
   1 Build landing page 2500.00 Open
   2 Migrate legacy CRM 4000.00 Open
   The second client received a 500, and mission 2 exists anyway.
```

La slide écrit `Database=HireMe` ; la démo utilise `HireMe_D02`. Il n'y a pas de vrai serveur mail : l'e-mail est un fichier déposé dans un dossier, et la démo supprime ce dossier pour simuler la panne.

### D03-solid

```text
S: three classes, three jobs
MissionValidator.IsValid: True
O, without the rule: one method, reopened for every new channel
Email to client@acme.example: Mission 42 is open
SMS to client@acme.example: Mission 42 is open
NotSupportedException: unknown channel 'telegram'
O: SmsChannel was added, Notifier did not change
Email to client@acme.example: Mission 42 is open
SMS to client@acme.example: Mission 42 is open
L: both classes compile, only one keeps the promise
FakeEmailSender: ok
BrokenEmailSender: NotSupportedException
L, birds: every Bird promises to fly, the ostrich cannot
Sparrow: flies
Ostrich: NotSupportedException
L, birds fixed: only the birds that can fly promise it
Sparrow: flies
Ostrich: is not asked to fly
I: the list page receives a reader, it has no Save method
reader.Find(1): Build a booking website
methods on IMissionReader: Find
D, without the rule: the class builds its own mail client
SmtpException: Failure sending mail.
no mail server here, so this class cannot even be tried
D: MissionPublisher receives its sender. In a test, a fake one:
emails recorded: 1
D: the same class, another sender plugged in, not one line changed:
Email to client@acme.example: Mission 1 published
```

### D11-lifetimes

```text
request 1
   singleton: menu #1, menu #1
   scoped   : table #1, table #1
   transient: napkin #1, napkin #2
request 2
   singleton: menu #1, menu #1
   scoped   : table #2, table #2
   transient: napkin #3, napkin #4
built in total: 1 menu, 2 tables, 4 napkins
```

### D13-config-layers

Le programme écrit une ligne et s'arrête : il n'ouvre aucun port et ne se connecte à aucune base.

```bash
dotnet run                        # Development, grâce à Properties/launchSettings.json
dotnet run --no-launch-profile    # Production : personne n'a dit Development
```

```text
Environment: Development | database server: from-appsettings-Development
Environment: Production | database server: (localdb)\MSSQLLocalDB
```

Puis donnez la même clé par une variable d'environnement. Dans PowerShell :

```powershell
$env:ConnectionStrings__HireMe = "Server=tcp:hireme-sql.database.windows.net,1433;Database=HireMe;Authentication=Active Directory Default;"
dotnet run --no-launch-profile
Remove-Item Env:ConnectionStrings__HireMe
```

Dans Git Bash :

```bash
ConnectionStrings__HireMe='Server=tcp:hireme-sql.database.windows.net,1433;Database=HireMe;Authentication=Active Directory Default;' dotnet run --no-launch-profile
```

```text
Environment: Production | database server: tcp:hireme-sql.database.windows.net,1433
```

Aucun fichier n'a changé. `dotnet run -- --layers` affiche en plus la liste des couches, de la plus basse à la plus haute.

### D14-structured-logging

```text
{"EventId":0,"LogLevel":"Information","Category":"HireMe.Api.MissionNotifier","Message":"Mission 3 published","State":{"{OriginalFormat}":"Mission 3 published"}}
{"EventId":0,"LogLevel":"Information","Category":"HireMe.Api.MissionNotifier","Message":"Mission 3 published","State":{"MissionId":3,"{OriginalFormat}":"Mission {MissionId} published"}}
```

Le même `Message` deux fois. Seule la seconde ligne a `"MissionId":3` dans `State`.

### D16-middleware-order

L'histoire : Azure appelle `/health` sans clé pour savoir si l'API est vivante. Le programme lance la même API deux fois ; seule la place de la ligne `UseHealthChecks` change. Pour chaque requête, il écrit les couches atteintes, dans l'ordre, et où la requête s'arrête. Dans le terminal, chaque couche a sa couleur (Spectre.Console).

```text
── VERSION A (the bug): the API key check is the FIRST line ────────────────────
   Program.cs, top to bottom:  1. API key check   2. health probe   3. endpoints

   Azure asks "are you alive?": GET /health, no key
      reaches the API key check: no key, 401, it stops here
      HTTP/1.1 401 Unauthorized
      Azure thinks the API is dead, and keeps restarting it.

   A visitor without a key: GET /v1/missions, no key
      reaches the API key check: no key, 401, it stops here
      HTTP/1.1 401 Unauthorized
      Refused, as wanted.

   You, with your key: GET /v1/missions + X-Api-Key
      reaches the API key check: key present, it lets it through
      reaches the health probe: not /health, it lets it through
      reaches the endpoint /v1/missions: answers 200
      HTTP/1.1 200 OK
      Works: this is why you never see the bug when you test.

── VERSION B (the slide): the health probe is moved UP, above the key check ────
   Program.cs, top to bottom:  1. health probe   2. API key check   3. endpoints

   Azure asks "are you alive?": GET /health, no key
      reaches the health probe: this is /health, it answers 200
      HTTP/1.1 200 OK
      Azure sees a healthy API.

   A visitor without a key: GET /v1/missions, no key
      reaches the health probe: not /health, it lets it through
      reaches the API key check: no key, 401, it stops here
      HTTP/1.1 401 Unauthorized
      Refused, as wanted.

   You, with your key: GET /v1/missions + X-Api-Key
      reaches the health probe: not /health, it lets it through
      reaches the API key check: key present, it lets it through
      reaches the endpoint /v1/missions: answers 200
      HTTP/1.1 200 OK
      Works: this is why you never see the bug when you test.

Rule: the top of Program.cs is the outer layer. 
A request meets the lines from top to bottom.
```

### D17-routes

Quatre requêtes. Pour chacune, le programme écrit quelle fonction a répondu et d'où viennent ses valeurs ; les quatre dernières lignes sont celles de la slide. Dans le terminal, la sortie est en couleur (Spectre.Console).

```text
── GET /v1/missions/7 ──────────────────────────────────────────────────────────
   function  : MapGet("/{id:int}") ran, with id = 7 taken from the URL
   answer    : HTTP/1.1 200 OK
   body      : {"id":7,"titleEn":"Website audit","budget":900}

── GET /v1/missions/999 ────────────────────────────────────────────────────────
   function  : MapGet("/{id:int}") ran, with id = 999 taken from the URL
   answer    : HTTP/1.1 404 Not Found

── GET /v1/missions/abc ────────────────────────────────────────────────────────
   function  : none. No route matches this address, so no function of yours ran.
   answer    : HTTP/1.1 404 Not Found

── POST /v1/missions ───────────────────────────────────────────────────────────
   body sent : {"titleEn":"Logo redesign","budget":1200}
   function  : MapPost("/") ran, with request built from the JSON body
   answer    : HTTP/1.1 201 Created
   Location  : /v1/missions/8
   body      : {"id":8,"titleEn":"Logo redesign","budget":1200}

── Summary (the four lines of the slide) ───────────────────────────────────────
GET  /v1/missions/7     200 OK          id = 7, from the URL
GET  /v1/missions/999   404 Not Found   the route matches, no mission 999
GET  /v1/missions/abc   404 Not Found   "abc" is not an int: no route matches
POST /v1/missions       201 Created     Location: /v1/missions/8
```

Les deux 404 ne viennent pas du même endroit : pour `/999`, la fonction a tourné et n'a rien trouvé ; pour `/abc`, aucune route ne correspond et aucune fonction n'a tourné.

### D18-validation

Trois versions de la même API reçoivent la même requête fausse (budget -50000). Toutes tournent en Production, comme sur Azure. Pour chaque requête, le programme écrit ce qui se passe à l'intérieur. Dans le terminal, la sortie est en couleur (Spectre.Console).

```text
── VERSION 1: the endpoint trusts what it receives ──────────────────
   A budget of -50000 (a typo)
      request  : POST /v1/missions  {"titleEn":"Logo redesign","budget":-50000}
      inside   : new Mission(...) throws ArgumentOutOfRangeException
      answer   : HTTP/1.1 500 Internal Server Error
      body     : 0 bytes, no content type
      The caller knows nothing. And 500 says: the server is broken.

── VERSION 2: the endpoint asks the validator first ─────────────────
   A budget of -50000 (a typo)
      request  : POST /v1/missions  {"titleEn":"Logo redesign","budget":-50000}
      inside   : the validator refuses, the mission is never built
      answer   : HTTP/1.1 400 Bad Request
      body     : 218 bytes, application/problem+json
      errors   : {"Budget":["'Budget' must be greater than '0'."]}
      The caller knows which field is wrong, and why.

   A budget of 1200
      request  : POST /v1/missions  {"titleEn":"Logo redesign","budget":1200}
      inside   : the validator accepts, the mission is built
      answer   : HTTP/1.1 201 Created
      body     : 48 bytes, application/json
      A valid request still works.

── VERSION 3 (best practice): a filter asks the validator ──────────────────────
   A budget of -50000 (a typo)
      request  : POST /v1/missions  {"titleEn":"Logo redesign","budget":-50000}
      inside   : the filter refuses, the endpoint never runs
      answer   : HTTP/1.1 400 Bad Request
      body     : 218 bytes, application/problem+json
      errors   : {"Budget":["'Budget' must be greater than '0'."]}
      The caller knows which field is wrong, and why.

   A budget of 1200
      request  : POST /v1/missions  {"titleEn":"Logo redesign","budget":1200}
      inside   : the endpoint runs: the filter let the request through
      answer   : HTTP/1.1 201 Created
      body     : 48 bytes, application/json
      A valid request still works.

── The solution has three pieces ───────────────────────────────────────────────
   1. the rule   : RuleFor(m => m.Budget).GreaterThan(0)
   2. the wiring : AddScoped<IValidator<...>, CreateMissionValidator>()
   3. the call   : validator.ValidateAsync(request), before anything else
```

- Version 1 : l'endpoint fait confiance au budget. L'exception n'est attrapée par personne : 500, corps vide.
- Version 2 : l'endpoint demande au validateur avant de faire quoi que ce soit : 400, avec le champ et la raison.
- Version 3 (bonne pratique) : le même résultat, mais l'appel au validateur est dans un filtre écrit une seule fois (`ValidationFilter<T>`). L'endpoint ne contient plus aucun code de validation.

### D20-check-constraint

Il faut LocalDB. Les étapes 2 et 6 n'utilisent que du SQL, sans passer par EF Core : c'est ce que fait le correcteur.

```text
1. EF Core creates the tables. The SQL it wrote for Missions:
   CREATE TABLE [Missions] (
       [Id] int NOT NULL IDENTITY,
       [TitleEn] nvarchar(200) NOT NULL,
       [Budget] decimal(18,2) NOT NULL,
       [Status] nvarchar(20) NOT NULL,
       CONSTRAINT [PK_Missions] PRIMARY KEY ([Id])
   );
2. Direct SQL, no API, no validator: INSERT a review with Rating = 7
   Id          ContractId  Rating
   ----------- ----------- -----------
             1           1           7
   (1 rows)
3. Two lines of configuration are added. EF Core turns them into this SQL:
   ALTER TABLE [Reviews] ADD CONSTRAINT [CK_Reviews_Rating_Range] CHECK ([Rating] BETWEEN 1 AND 5);
4. Run it while the row with Rating = 7 is still there:
   Msg 547, Level 16, State 0
   The ALTER TABLE statement conflicted with the CHECK constraint "CK_Reviews_Rating_Range". The conflict occurred in database "HireMe_D20", table "dbo.Reviews", column 'Rating'.
5. DELETE FROM Reviews WHERE Rating = 7, then run it again:
   constraint CK_Reviews_Rating_Range added
6. The same INSERT with Rating = 7:
   Msg 547, Level 16, State 0
   The INSERT statement conflicted with the CHECK constraint "CK_Reviews_Rating_Range". The conflict occurred in database "HireMe_D20", table "dbo.Reviews", column 'Rating'.
   The statement has been terminated.
   Id          ContractId  Rating
   ----------- ----------- -----------
   (0 rows)
```

Sur les slides, ce SQL vient de `dotnet ef migrations add` et `dotnet ef database update`. La démo demande le même calcul à EF Core, sans l'outil `dotnet ef` : une seule commande suffit.

### D21-query-lab

Il faut LocalDB. Les temps changent selon la machine. Dans le terminal, la sortie est en couleur (Spectre.Console) : en vert ce qui va bien, en rouge le piège. Chaque expérience a un petit dessin, et deux graphiques en barres comparent les chiffres.

```text
0. database HireMe_D21 created: 500 missions, 100 of them Open

── 1. IQueryable<Mission>: the filter becomes SQL ──────────────────────────────
   database, 500 missions ──WHERE Status = 'Open'──► 100 rows ──► your PC
   open missions: 100 | rows that left the database: 100
   SQL: SELECT ... FROM [Missions] AS [m] WHERE [m].[Status] = N'Open'

── 2. IEnumerable<Mission>: the filter runs in C# ──────────────────────────────
   database, 500 missions ──► 500 rows ──► your PC ──filter in C#──► 100 kept
   open missions: 100 | rows that left the database: 500
   SQL: SELECT ... FROM [Missions] AS [m]
                Rows sent to your PC
   IQueryable   █████ 100
   IEnumerable  ███████████████████████████████████████████ 500
   => Same 100 missions on screen. One word decides who does the filtering.

── 3. N+1: one query for the list, then one more for each mission ──────────────
   your PC ──1 query──► the list, then ──500 queries──► one per mission
   items: 500 | proposals counted: 750 | 200 ms
   commands executed: 501 (failed: 0)

── 4. Projection: the same list in one query ───────────────────────────────────
   your PC ──1 query──► the list with its counts, all at once
   items: 500 | proposals counted: 750 | 29 ms
   commands executed: 1 (failed: 0)
   SELECT [m].[Id], [m].[TitleEn], (
       SELECT COUNT(*)
       FROM [Proposals] AS [p]
       WHERE [m].[Id] = [p].[MissionId])
   FROM [Missions] AS [m]
                SQL commands sent
   in a loop    ███████████████████████████████████████████ 501
   one query    1
   => Same list, same numbers. A query written inside a loop is the trap.

── 5. Two people load the same mission, then both save ─────────────────────────
   client     loads ──► sets Cancelled ──► saves: ok
   freelancer loads ──────────────────────────────► sets InProgress ──► refused
   first save (Cancelled): ok
   second save (InProgress): refused
   Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException
   The database operation was expected to affect 1 row(s), but actually
   affected 0 row(s); data may have been modified or deleted since entities
   were loaded.
   status in the database: Cancelled
   => The second save loses, loudly. Nobody overwrites the other in silence.

── 6. One SaveChanges with a valid change and an invalid one ───────────────────
   mission ─► InProgress (valid)  +  proposal for a missing mission (invalid)
   one SaveChanges ──► nothing is saved
   DbUpdateException: the proposal points at a mission that does not exist
   mission status in the database: Open (the valid change was not saved)
   => All or nothing: the database never keeps half of an operation.
```

Expériences 1 et 2 : le même filtre, fait par la base (100 lignes voyagent) ou par votre PC (500 lignes voyagent). Expériences 3 et 4 : la même liste, en 501 commandes ou en une seule. Expérience 5 : deux personnes modifient la même mission, la seconde est refusée. Expérience 6 : un `SaveChanges` enregistre tout, ou rien.

### D22-result-pattern

Les deux versions tournent en Production. Le `traceId` change à chaque lancement.

```text
1. the handler throws (naive version)
   POST /v1/missions/1/proposals/2/accept
   HTTP/1.1 500 Internal Server Error
   {"type":"https://tools.ietf.org/html/rfc9110#section-15.6.1","title":"An error occurred while processing your request.","status":500,"traceId":"0HNQ8OKSGCH1Q:00000001"}
   POST /v1/missions/2/proposals/3/accept
   HTTP/1.1 200 OK
   {"proposalId":3,"missionId":2,"status":"Accepted"}

2. the handler returns a Result
   POST /v1/missions/1/proposals/2/accept
   HTTP/1.1 409 Conflict
   {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.10","title":"Conflict","status":409,"detail":"Mission already has an accepted proposal","traceId":"0HNQ8OKSGCH1R:00000001"}
   POST /v1/missions/2/proposals/3/accept
   HTTP/1.1 200 OK
   {"proposalId":3,"missionId":2,"status":"Accepted"}
```

La mission 1 a déjà une proposition acceptée, la mission 2 non. Les données sont en mémoire.

### D23-feature-folders-and-tests

Il faut LocalDB (base `HireMe_D23`). Le dossier `HireMe.Api` est l'arbre de la slide ; le test de la slide est dans `HireMe.Tests/AcceptProposalTests.cs`.

```bash
cd M01-console-demos/D23-feature-folders-and-tests
dotnet test
```

```text
Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3, Duration: 5 s - HireMe.Tests.dll (net10.0)
```

Deux tests appellent le handler avec une base en mémoire et un `FakeEmailSender`. Le troisième lance la vraie API sur LocalDB et vérifie le 409.

### D24-background-and-timeout

L'étape 3 attend vraiment 30 secondes. L'API de change est un faux, dans le même programme : aucun réseau.

```text
1. the host starts. Nobody sends a request, and the sweep runs anyway:
   [OverdueInvoiceSweep] 1 overdue invoices
2. the timeouts in force:
   a plain HttpClient waits                 : 00:01:40
   with AddStandardResilienceHandler, in all: 00:00:30
   each attempt                             : 00:00:10, retried up to 3 times
3. calling a rate API that never answers. Wait 30 seconds...
   Polly.Timeout.TimeoutRejectedException: The operation didn't complete within the allowed timeout of '00:00:30'.
   gave up after 30.1 s, 3 attempts
```

### D25-secret-in-git-history

Il faut Git. Le programme crée un petit dépôt dans votre dossier temporaire, avec un faux mot de passe. Vos identifiants de commit seront différents.

```text
1. the file today, after the "fix" commit
   "Sup3rSecret" in src/HireMe.Api/appsettings.json: 0
2. the history
   $ git log --oneline -S "Sup3rSecret"
   577a11a fix: remove password from appsettings
   82c854f feat: add database connection
3. the file as it was one commit ago
   $ git show HEAD~1:src/HireMe.Api/appsettings.json
   Password=Sup3rSecret!

The repository is still there, to type the commands yourself:
   cd C:\Users\<vous>\AppData\Local\Temp\hireme-d25-aacf84b7
```

### D26-secrets-by-environment

Trois lancements, un par ligne de la slide. Le programme n'affiche jamais le mot de passe.

```bash
dotnet run --no-launch-profile
```

```text
[Production] ConnectionStrings:HireMe is not configured
```

```bash
dotnet user-secrets set "ConnectionStrings:HireMe" "Server=(localdb)\MSSQLLocalDB;Database=HireMe;Trusted_Connection=True;"
dotnet run
```

```text
[Development] source: JsonConfigurationProvider for 'secrets.json' (Optional) | server: (localdb)\MSSQLLocalDB | password: no
```

Puis la variable d'environnement, avec un faux mot de passe. Dans PowerShell :

```powershell
$env:ConnectionStrings__HireMe = "Server=sql-hireme-dev.database.windows.net;Database=HireMe;User Id=hireme;Password=not-a-real-password;"
dotnet run --no-launch-profile
Remove-Item Env:ConnectionStrings__HireMe
```

```text
[Production] source: EnvironmentVariablesConfigurationProvider | server: sql-hireme-dev.database.windows.net | password: yes
```

Pour remettre la machine comme avant : `dotnet user-secrets clear`.

### D27-paging-and-telemetry

Il faut LocalDB. Les durées changent selon la machine ; les deux tailles sont celles de la slide.

```text
1. GET /v1/missions?page=3&pageSize=20
   1437 bytes
   ORDER BY [m].[Id]
   OFFSET @p ROWS FETCH NEXT @p1 ROWS ONLY
2. GET /v1/missions/all (no paging)
   18074 bytes
3. a request that arrives with a tracking number (the traceparent header)
   sent     : 4bf92f3577b34da6a3ce929d0e0e4736
   API says : {"traceId":"4bf92f3577b34da6a3ce929d0e0e4736"}
4. the metric .NET recorded for each request, without any code of ours
   http.server.request.duration = 974.3 ms | route /v1/missions | status 200
   http.server.request.duration = 196.2 ms | route /v1/missions/all | status 200
   http.server.request.duration = 16.8 ms | route /v1/trace | status 200
```

### D15-request-pipeline

Les quatre couches de l'image de la slide. Chaque couche écrit une ligne quand la requête entre (`-->`) et quand la réponse ressort (`<--`). Dans le terminal, chaque couche a sa couleur et chaque requête commence par une ligne de titre (Spectre.Console) ; le texte est celui-ci :

```text
1. a client, allowed
   --> 1. error handling
     --> 2. identity check
       --> 3. access check
         * your endpoint: POST /v1/missions
       <-- 3. back through the access layer: nothing is checked again
     <-- 2. back through the identity layer: nothing is checked again
   <-- 1. error handling            (response: 201)
   the caller receives: HTTP/1.1 201 Created

2. nobody (no identity)
   --> 1. error handling
     --> 2. identity check
       2. nobody: 401, the request turns back here
   <-- 1. error handling            (response: 401)
   the caller receives: HTTP/1.1 401 Unauthorized

3. a freelancer (known, but not allowed)
   --> 1. error handling
     --> 2. identity check
       --> 3. access check
         3. not a client: 403, the request turns back here
     <-- 2. back through the identity layer: nothing is checked again
   <-- 1. error handling            (response: 403)
   the caller receives: HTTP/1.1 403 Forbidden

4. a client, and the endpoint has a bug
   --> 1. error handling
     --> 2. identity check
       --> 3. access check
         * your endpoint: POST /v1/missions
     1. caught InvalidOperationException: it becomes a 500
   <-- 1. error handling            (response: 500)
   the caller receives: HTTP/1.1 500 Internal Server Error
```

Requête 2 : l'endpoint ne tourne jamais. Requête 4 : c'est la couche la plus extérieure qui transforme le bug en 500.

### D19-three-guards

Trois blocs, un par réglage de la slide. Dans le terminal, la sortie est en couleur (Spectre.Console).

Le bloc 1 dessine l'échange pour deux sites : la page, le navigateur et l'API, avec les quatre étapes et, pour chaque en-tête, qui l'écrit.

```text
── 1. CORS: which web sites may call the API from a browser ────────────────────
   A page of https://hireme.example (our own Angular site)

      THE PAGE              THE BROWSER                         THE API
         │  1. get the missions │                                      │
         │─────────────────────►│                                      │
         │                      │  2. the browser adds                 │
         │                      │     Origin: https://hireme.example   │
         │                      │─────────────────────────────────────►│
         │                      │  3. site in the API's list? YES      │
         │                      │     the API answers 200 OK           │
         │                      │     the API adds                     │
         │                      │     Access-Control-Allow-Origin:     │
         │                      │     https://hireme.example           │
         │                      │◄─────────────────────────────────────│
         │  4. gets the missions│  header present: allowed             │
         │◄─────────────────────│                                      │

   A page of https://evil.example (a site we do not know)

      THE PAGE              THE BROWSER                         THE API
         │  1. get the missions │                                      │
         │─────────────────────►│                                      │
         │                      │  2. the browser adds                 │
         │                      │     Origin: https://evil.example     │
         │                      │─────────────────────────────────────►│
         │                      │  3. site in the API's list? NO       │
         │                      │     the API answers 200 OK           │
         │                      │     the API adds nothing:            │
         │                      │     no Access-Control-Allow-Origin   │
         │                      │◄─────────────────────────────────────│
         │  4. gets an error    │  header missing: answer thrown away  │
         │◄─────────────────────│                                      │

   Who writes which header
   - Origin is written by the browser, by itself. The page cannot change it.
   - Access-Control-Allow-Origin is written by the API, for a listed site only.
   - The browser makes the decision. The API answered 200 both times.
   So: CORS protects your users in their browser. curl, Postman or a script
   are not browsers: they never look at that header and simply get the data.

── 2. Rate limiting: 3 searches per 10 seconds, a robot sends 5 ────────────────
   request 1: HTTP/1.1 200 OK  served
   request 2: HTTP/1.1 200 OK  served
   request 3: HTTP/1.1 200 OK  served
   request 4: HTTP/1.1 429 Too Many Requests  refused, Retry-After: 10 seconds
   request 5: HTTP/1.1 429 Too Many Requests  refused, Retry-After: 10 seconds
   The solution has two halves
   - The API answers 429 and says when to come back (Retry-After header).
   - The caller waits that long, then tries again, instead of hammering.

── 3. Health check: Azure asks "are you alive?" ────────────────────────────────
   GET /health, no key, no login: HTTP/1.1 200 OK, body: Healthy
```

Bloc 1 : l'API répond 200 aux deux sites. Le navigateur écrit l'en-tête `Origin` ; l'API écrit `Access-Control-Allow-Origin`, seulement pour un site de sa liste ; et c'est le navigateur qui décide si la page reçoit la réponse. Bloc 2 : la limite est de 3 recherches par 10 secondes. Bloc 3 : `/health` répond sans clé ni connexion.

### D28-builtin-validation

```text
── 1. A bad shape: an empty title and a budget of -50 ──────────────────────────
   One field is enough to decide: the built-in validation answers.
   built-in validation         : HTTP/1.1 400 Bad Request
      TitleEn: The TitleEn field is required.
      Budget: The field Budget must be between 1 and 1000000.
── 2. A business rule: an urgent mission at 200 ────────────────────────────────
   The rule needs two fields (urgent AND budget): an attribute cannot see it.
   built-in validation alone   : HTTP/1.1 201 Created
   built-in + FluentValidation : HTTP/1.1 400 Bad Request
      Budget: An urgent mission costs more than 500.
── 3. A valid request: an urgent mission at 1200 ───────────────────────────────
   built-in + FluentValidation : HTTP/1.1 201 Created
```

Bloc 1 : un seul champ suffit pour décider, la validation intégrée répond 400. Bloc 2 : la règle « une mission urgente coûte plus de 500 » regarde deux champs ; la validation intégrée seule laisse passer (201), FluentValidation refuse (400). La question à se poser : « ce champ suffit-il, tout seul, pour décider ? »

### D29-named-query-filter

Il faut LocalDB.

```text
0. database HireMe_D29 created: 5 missions, 2 of them marked as deleted
1. The list page asks for all missions. Nobody wrote a WHERE:
   missions returned: 3
   SELECT [m].[Id], [m].[Budget], [m].[IsDeleted], [m].[TitleEn] FROM [Missions] AS [m] WHERE [m].[IsDeleted] = CAST(0 AS bit)
2. A new query, written later by someone who forgot about deleted missions:
   missions over 1000 returned: 2 (Logo redesign, Booking website)
   SELECT [m].[Id], [m].[Budget], [m].[IsDeleted], [m].[TitleEn] FROM [Missions] AS [m] WHERE [m].[IsDeleted] = CAST(0 AS bit) AND [m].[Budget] > 1000.0
3. The administrator's page switches this one filter off, by its name:
   missions returned: 5, of which deleted: 2
   SELECT [m].[Id], [m].[Budget], [m].[IsDeleted], [m].[TitleEn] FROM [Missions] AS [m]
```

Les blocs 1 et 2 n'ont écrit aucun `WHERE` sur `IsDeleted` : EF Core l'ajoute lui-même. Au bloc 3, la page de l'administrateur coupe ce filtre, et lui seul, par son nom.

### D31-ef-core-or-dapper

Il faut LocalDB. Les temps du bloc 3 changent d'un PC à l'autre et d'un lancement à l'autre.

```text
0. database HireMe_D31 created: 3 missions, 2 of them over 1000
1. EF Core: you write C#, EF Core writes the SQL
   2 missions: Booking website (4500), Logo redesign (1200)
   SQL written by EF Core: SELECT [m].[Id], [m].[Budget], [m].[TitleEn] FROM [Missions] AS [m] WHERE [m].[Budget] > 1000.0
2. Dapper: you write the SQL, Dapper fills the objects
   2 missions: Booking website (4500), Logo redesign (1200)
   SQL written by you:     SELECT Id, TitleEn, Budget FROM Missions WHERE Budget > @min
3. Speed: 5000 missions are added, then all the missions are read 40 times
   EF Core                  :  47.4 ms per read   it remembers every object, in case you change it
   EF Core + AsNoTracking() :   9.5 ms per read   read only: nothing to remember
   Dapper                   :   4.3 ms per read
   Reading for display? Say AsNoTracking(). The rest is a few milliseconds.
```

Blocs 1 et 2 : les deux renvoient les mêmes missions. Avec EF Core, vous écrivez du C# et il écrit le SQL ; avec Dapper, vous écrivez le SQL et il remplit vos objets. Bloc 3 : par défaut, EF Core garde en mémoire chaque objet lu, au cas où vous le modifieriez ; `AsNoTracking()` lui dit que vous ne faites que lire, et la lecture devient plusieurs fois plus rapide. Dapper reste un peu devant.
