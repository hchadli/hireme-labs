# Lab — changez d'environnement sans changer de code (M01, partie 7)

Une API HireMe minuscule. Vous la lancez deux fois, sans modifier un seul fichier, et elle démarre dans deux environnements différents.

Il faut le SDK .NET 10.

## 1. Premier lancement

```bash
cd M01-dotnet-fundamentals/labs/environment-lab/HireMe.Api
dotnet run
```

Cherchez cette ligne dans le terminal, et notez le dernier mot :

```text
      Hosting environment: Development
```

Arrêtez l'API avec `Ctrl+C`.

## 2. Second lancement

```bash
dotnet run --no-launch-profile
```

Notez encore le dernier mot :

```text
      Hosting environment: Production
```

Arrêtez l'API avec `Ctrl+C`.

## 3. Pourquoi ?

1. Ouvrez `Program.cs`. Le mot `Development` y est-il écrit ?
2. Ouvrez `Properties/launchSettings.json`. Trouvez la ligne qui explique le premier lancement.
3. Expliquez à votre voisin ce que fait `--no-launch-profile`, et pourquoi Azure démarre votre API en `Production`.

**Réussi si :** vous avez vu `Development` puis `Production`, sans modifier un seul fichier, et vous savez montrer la ligne responsable.

## Pour aller plus loin

Dans PowerShell, choisissez vous-même l'environnement, comme le fait un hébergeur :

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Staging"
dotnet run --no-launch-profile
Remove-Item Env:ASPNETCORE_ENVIRONMENT
```

## La suite : une sonde de santé

Plus loin dans le cours, vous ajoutez deux lignes à `Program.cs` :

```csharp
builder.Services.AddHealthChecks();   // before builder.Build()
// ...
app.MapHealthChecks("/health");       // after builder.Build()
```

**Réussi si :** `http://localhost:5110/health` affiche `Healthy`.
