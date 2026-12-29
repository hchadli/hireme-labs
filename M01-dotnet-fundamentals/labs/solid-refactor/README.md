# M01 — Ce code fonctionne. Qu'est-ce qui le rend difficile à changer ?

Une petite API HireMe en trois fichiers. Elle compile, elle répond, elle fait ce qu'on lui demande.
Votre travail : trouver ce qui la rend difficile à faire évoluer, puis la corriger.

## Lancer l'API

```bash
cd M01-dotnet-fundamentals/labs/solid-refactor/HireMe.Api
dotnet run
```

Ensuite, avec l'adresse affichée (`Now listening on: http://localhost:…`) :

```bash
# Créer une mission
curl -X POST http://localhost:<port>/v1/missions -H "Content-Type: application/json" -d "{\"titleEn\":\"Logo redesign\",\"budget\":800}"

# Publier la mission 1 et prévenir le client par SMS
curl -X POST http://localhost:<port>/v1/missions/1/publish -H "Content-Type: application/json" -d "{\"clientEmail\":\"client@acme.example\",\"channel\":\"sms\"}"

# Lire une mission archivée
curl -i http://localhost:<port>/v1/archive/1
```

## Ce que vous devez faire

1. **Lisez** les trois fichiers : `Program.cs`, `MissionService.cs`, `Infrastructure.cs`.
2. **À deux**, listez chaque problème et la lettre **SOLID** qu'il viole
   (ou **DRY**, ou **encapsulation**).
3. **Corrigez-en un**, et préparez une phrase pour expliquer votre choix.

## Quelques questions pour vous guider

- Combien de choses différentes fait `MissionService.Publish` ?
- Que faut-il modifier pour ajouter un canal WhatsApp ?
- Que se passe-t-il quand on appelle `GET /v1/archive/1` ? Pourquoi ?
- Combien de méthodes d'`IMissionRepository` l'archive utilise-t-elle vraiment ?
- Comment testeriez-vous `Publish` sans écrire dans un fichier ni envoyer de SMS ?
