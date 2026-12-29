# Solution — changez d'environnement sans changer de code

Le code de départ est dans `M01-dotnet-fundamentals/labs/environment-lab`.

## Pourquoi deux environnements ?

| Commande | Environnement | Qui le décide |
|---|---|---|
| `dotnet run` | `Development` | la ligne `"ASPNETCORE_ENVIRONMENT": "Development"` de `Properties/launchSettings.json` |
| `dotnet run --no-launch-profile` | `Production` | personne : le fichier est ignoré, et .NET prend sa valeur par défaut |

Le mot `Development` n'est pas dans `Program.cs`. C'est celui qui lance l'application qui choisit. Azure n'utilise pas `launchSettings.json` : votre API y démarre donc en `Production`.

## La sonde de santé

Deux lignes de plus dans `Program.cs` : `AddHealthChecks()` avant `Build()`, `MapHealthChecks("/health")` après.

```bash
cd M01-dotnet-fundamentals/solutions/environment-lab/HireMe.Api
dotnet run
```

`http://localhost:5110/health` affiche `Healthy`.
