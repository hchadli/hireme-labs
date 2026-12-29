# Solution — SOLID : refactoriser HireMe

Le code de départ est dans `M01-dotnet-fundamentals/labs/solid-refactor`. Voici les problèmes à trouver, puis une correction possible.

## Les problèmes

| Où | Problème | Principe |
|---|---|---|
| `MissionService.Publish` | valide, change le statut, écrit le log, notifie, formate la réponse : 5 métiers | **S** |
| `MissionService.Publish` | `if (channel == "email") … else if (channel == "sms")` : un nouveau canal oblige à modifier la méthode | **O** |
| `ArchiveRepository.Save/Delete` | implémente l'interface mais lève `NotSupportedException` : `GET /v1/archive/1` répond 500 | **L** |
| `IMissionRepository` | 7 méthodes, dont l'export CSV et le rapport hebdomadaire ; l'archive n'en a besoin que d'une | **I** |
| `new MissionService()`, `new EmailNotifier()`, `new SmsNotifier()`, `File.AppendAllText`, `DateTime.Now` | la classe fabrique ses outils : impossible à tester sans console ni fichier | **D** |
| `Program.cs` et `MissionService` | la règle « budget > 0 » est écrite deux fois | **DRY** |
| `Mission` | tous les setters sont publics, `Status` est un texte libre : n'importe qui peut mettre `"Banana"` | **Encapsulation** |
| `Database` | liste statique partagée par tout le monde | **D** (et pas thread-safe) |

## Une correction possible

- `MissionPublisher` reçoit ses outils par le constructeur : on peut le tester sans console ni fichier.
- Chaque canal implémente `INotificationChannel` : ajouter WhatsApp, c'est ajouter une classe.
- `IMissionReader` et `IMissionWriter` remplacent la grosse interface : l'archive n'implémente que la lecture.
- `Mission` protège ses règles avec `Mission.Create` et `mission.Publish()`.

## Lancer la solution

```bash
cd M01-dotnet-fundamentals/solutions/solid-refactor/HireMe.Api
dotnet run
```

| Appel | Code de départ | Solution |
|---|---|---|
| Publier la mission 1 | 200 | 200 |
| La publier une seconde fois | 400 | 409 |
| `GET /v1/archive/1` | 500 (`NotSupportedException`) | 200 |
| Créer une mission avec un budget de -5 | 400 | 400 |
