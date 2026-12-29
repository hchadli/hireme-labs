# Solution — un singleton qui garde un `DbContext`

Le code de départ est dans `M01-dotnet-fundamentals/labs/captive-dependency`. Un seul mot change, dans `Program.cs` :

```csharp
builder.Services.AddSingleton<MissionNotifier>();   // before: one notifier for the whole application
builder.Services.AddScoped<MissionNotifier>();      // after: one notifier per request
```

## Pourquoi ?

`MissionNotifier` reçoit un `HireMeDbContext`, qui vit le temps d'une requête. En singleton, le notifier vit aussi longtemps que l'application et garde son premier `DbContext` pour toujours. Ce `DbContext` a déjà lu le client en mémoire : il ne voit jamais la nouvelle adresse.

**La règle :** un service ne doit pas vivre plus longtemps que les outils qu'il reçoit.

En `Development`, .NET vérifie cette règle et refuse de démarrer. En `Production`, il ne vérifie pas : le bug se tait.

## Vérifier

```bash
cd M01-dotnet-fundamentals/solutions/captive-dependency/HireMe.Api
dotnet run --launch-profile Development
```

L'API démarre. Rejouez les trois requêtes de l'énoncé : les deux lignes `DbContext` d'une même requête portent le même identifiant, et le second e-mail part à `new@acme.example`.
