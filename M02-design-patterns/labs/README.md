# Labs — M02 « Les design patterns »

Trois labs, à faire **dans votre propre repository HireMe** (celui que vous avez créé dans votre Azure DevOps à la fin du module précédent). Chaque lab continue le précédent. À la fin, votre HireMe a la forme qu'il gardera pendant tout le cours :

```text
HireMe/
├── HireMe.slnx
├── HireMe.Domain/            les objets du métier et leurs règles
├── HireMe.Application/       les cas d'usage (queries, commands, handlers)
├── HireMe.Infrastructure/    le stockage
└── HireMe.Api/               les endpoints et Program.cs
```

Il faut le SDK **.NET 10**. Toutes les commandes se lancent depuis la racine de votre repository, là où se trouve le dossier `HireMe.Api`.

Vous n'avez pas encore de dossier `HireMe.Api` ? Créez-le d'abord :

```bash
dotnet new web -n HireMe.Api
dotnet new gitignore
```

Les démos qui montrent chaque idée sont dans `M02-design-patterns/demos`. La démo `P02-clean-architecture` contient presque tous les fichiers du lab 2 : ouvrez-la à côté.

---

## Lab 1 — Quatre projets (15 min)

**But :** donner à HireMe ses quatre projets, et voir le compilateur refuser une référence dans le mauvais sens.

### 1. Créez la solution et les trois projets qui manquent

```bash
dotnet new sln -n HireMe
dotnet new classlib -n HireMe.Domain
dotnet new classlib -n HireMe.Application
dotnet new classlib -n HireMe.Infrastructure
```

Supprimez le fichier `Class1.cs` créé dans chacun des trois nouveaux projets.

### 2. Ajoutez les projets à la solution, puis les références

```bash
dotnet sln add HireMe.Domain HireMe.Application HireMe.Infrastructure HireMe.Api
dotnet add HireMe.Application    reference HireMe.Domain
dotnet add HireMe.Infrastructure reference HireMe.Application
dotnet add HireMe.Api            reference HireMe.Application HireMe.Infrastructure
```

### 3. Créez `HireMe.Domain/Mission.cs`

```csharp
namespace HireMe.Domain;

// A mission and its rule. This project references no other project.
public class Mission
{
    public int Id { get; }
    public string Title { get; }
    public decimal Budget { get; }

    public Mission(int id, string title, decimal budget)
    {
        if (budget <= 0) throw new ArgumentException("A budget must be positive.");

        Id = id;
        Title = title;
        Budget = budget;
    }
}
```

### 4. Essayez de casser la règle

Ajoutez cette ligne tout en haut de `Mission.cs`, puis lancez `dotnet build` :

```csharp
using HireMe.Infrastructure;
```

Vous devez lire :

```text
error CS0234: The type or namespace name 'Infrastructure' does not exist in the namespace 'HireMe'
```

Retirez la ligne et relancez `dotnet build`.

**Réussi si :** `dotnet build` affiche `0 Error(s)`, et vous avez vu l'erreur `CS0234`.

```bash
git add .
git commit -m "feat: split HireMe into four projects"
```

---

## Lab 2 — Votre première query (15 min)

**But :** faire répondre `GET /v1/missions`, avec le cas d'usage dans Application et le stockage dans Infrastructure.

### 1. `HireMe.Application/Missions/IMissionRepository.cs`

```csharp
using HireMe.Domain;

namespace HireMe.Application.Missions;

// What the use cases need from storage. Implemented in HireMe.Infrastructure.
public interface IMissionRepository
{
    IReadOnlyList<Mission> GetAll();
}
```

### 2. `HireMe.Application/Missions/GetMissions/GetMissions.cs`

```csharp
namespace HireMe.Application.Missions.GetMissions;

// A query: a question. It changes nothing.
public record GetMissions;

public record MissionSummary(int Id, string Title, decimal Budget);

public class GetMissionsHandler(IMissionRepository repository)
{
    public IReadOnlyList<MissionSummary> Handle(GetMissions query) =>
        repository.GetAll()
                  .Select(mission => new MissionSummary(mission.Id, mission.Title, mission.Budget))
                  .ToList();
}
```

### 3. `HireMe.Infrastructure/InMemoryMissionRepository.cs`

```csharp
using HireMe.Application.Missions;
using HireMe.Domain;

namespace HireMe.Infrastructure;

// How missions are stored today: a list in memory. A database replaces it later in the course.
public class InMemoryMissionRepository : IMissionRepository
{
    private readonly List<Mission> missions =
    [
        new Mission(1, "Logo redesign", 1200m),
        new Mission(2, "Booking website", 4500m),
    ];

    public IReadOnlyList<Mission> GetAll() => missions;
}
```

### 4. `HireMe.Api/Program.cs`

Gardez votre `/health`. Le fichier complet ressemble à ceci :

```csharp
using HireMe.Application.Missions;
using HireMe.Application.Missions.GetMissions;
using HireMe.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IMissionRepository, InMemoryMissionRepository>();
builder.Services.AddScoped<GetMissionsHandler>();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/v1/missions", (GetMissionsHandler handler) => handler.Handle(new GetMissions()));

app.Run();
```

### 5. Lancez

```bash
dotnet run --project HireMe.Api
```

Ouvrez dans le navigateur l'adresse affichée par la commande, suivie de `/v1/missions`.

**Réussi si :** vous voyez vos deux missions.

```json
[{"id":1,"title":"Logo redesign","budget":1200},{"id":2,"title":"Booking website","budget":4500}]
```

```bash
git add .
git commit -m "feat: list missions with a query handler"
```

---

## Lab final — `CreateMission`, envoyée par le médiateur (25 min)

**But :** ajouter une command, et faire passer la query et la command par le médiateur. À la fin, `Program.cs` ne nomme plus aucun handler.

### 1. Ajoutez les paquets

```bash
dotnet add HireMe.Application package Mediator.Abstractions
dotnet add HireMe.Api package Mediator.SourceGenerator
```

### 2. La query passe par le médiateur

Remplacez le contenu de `HireMe.Application/Missions/GetMissions/GetMissions.cs` :

```csharp
using Mediator;

namespace HireMe.Application.Missions.GetMissions;

// A query: a question. It changes nothing.
public record GetMissions : IQuery<IReadOnlyList<MissionSummary>>;

public record MissionSummary(int Id, string Title, decimal Budget);

public class GetMissionsHandler(IMissionRepository repository)
    : IQueryHandler<GetMissions, IReadOnlyList<MissionSummary>>
{
    public ValueTask<IReadOnlyList<MissionSummary>> Handle(GetMissions query, CancellationToken cancellationToken)
    {
        IReadOnlyList<MissionSummary> summaries = repository.GetAll()
            .Select(mission => new MissionSummary(mission.Id, mission.Title, mission.Budget))
            .ToList();

        return ValueTask.FromResult(summaries);
    }
}
```

### 3. La command

Ajoutez `Add` à l'interface `IMissionRepository` :

```csharp
int Add(string title, decimal budget);
```

Et à `InMemoryMissionRepository` :

```csharp
public int Add(string title, decimal budget)
{
    var mission = new Mission(missions.Count + 1, title, budget);
    missions.Add(mission);
    return mission.Id;
}
```

Créez `HireMe.Application/Missions/CreateMission/CreateMission.cs` :

```csharp
using Mediator;

namespace HireMe.Application.Missions.CreateMission;

// A command: an intention. It changes something and returns the new id.
public record CreateMission(string Title, decimal Budget) : ICommand<int>;

public class CreateMissionHandler(IMissionRepository repository) : ICommandHandler<CreateMission, int>
{
    public ValueTask<int> Handle(CreateMission command, CancellationToken cancellationToken)
    {
        int id = repository.Add(command.Title, command.Budget);
        return ValueTask.FromResult(id);
    }
}
```

### 4. `HireMe.Api/Program.cs`

```csharp
using HireMe.Application.Missions;
using HireMe.Application.Missions.CreateMission;
using HireMe.Application.Missions.GetMissions;
using HireMe.Infrastructure;
using Mediator;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IMissionRepository, InMemoryMissionRepository>();
builder.Services.AddMediator(options =>
{
    options.Assemblies = [typeof(GetMissions)];             // where the handlers live: HireMe.Application
    options.ServiceLifetime = ServiceLifetime.Scoped;       // one handler per request
});

var app = builder.Build();

app.MapHealthChecks("/health");

app.MapGet("/v1/missions", async (IMediator mediator, CancellationToken cancellationToken) =>
    Results.Ok(await mediator.Send(new GetMissions(), cancellationToken)));

app.MapPost("/v1/missions", async (CreateMission command, IMediator mediator, CancellationToken cancellationToken) =>
{
    int id = await mediator.Send(command, cancellationToken);
    return Results.Created($"/v1/missions/{id}", new { id });
});

app.Run();
```

### 5. Lancez et testez

```bash
dotnet run --project HireMe.Api
```

Dans un second terminal, en remplaçant le port par celui que la commande affiche :

```bash
curl -i -X POST http://localhost:5000/v1/missions -H "Content-Type: application/json" -d "{\"title\":\"Mobile app\",\"budget\":8000}"
```

**Réussi si :** la réponse est `201 Created` avec `{"id":3}`, et `/v1/missions` montre ensuite **trois** missions.

La liste revient à deux missions quand vous relancez l'API : c'est normal, elle est en mémoire. La base de données arrive plus tard dans le cours.

```bash
git add .
git commit -m "feat: create a mission through the mediator"
git push
```

### Si vous avez fini avant les autres

Ajoutez un `LoggingBehavior` comme celui de la démo `P05-mediator-package`, enregistrez-le dans `Program.cs`, et regardez la console de l'API à chaque appel.

---

## Ce repository reste la base du cours

La base de données, l'authentification, les pipelines et le déploiement s'ajouteront à ces quatre projets. Assurez-vous que le lab final fonctionne avant le cours suivant.
