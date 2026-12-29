# Démo — un singleton qui garde un `DbContext` (M01, partie 7)

Le code des slides « Le conteneur .NET branche les outils à votre place » et « Un singleton qui garde un `DbContext` ».

Une petite API HireMe qui publie une mission et prévient le client par e-mail. Elle contient **un** bug de durée de vie, dans `Program.cs`. Aucune base à installer : les données sont en mémoire.

Il faut le SDK .NET 10.

## 1. En Development : l'API refuse de démarrer

```bash
cd M01-dotnet-fundamentals/labs/captive-dependency/HireMe.Api
dotnet run --launch-profile Development
```

```text
 ---> System.InvalidOperationException: Cannot consume scoped service
 'HireMe.Api.HireMeDbContext' from singleton 'HireMe.Api.MissionNotifier'.
```

## 2. En Production : elle démarre, et le bug se tait

```bash
dotnet run --launch-profile Production
```

Dans un second terminal, publiez une mission, changez l'adresse du client, puis publiez une autre mission :

```bash
curl.exe -X POST http://localhost:5080/v1/missions/1/publish
curl.exe -X PUT "http://localhost:5080/v1/clients/1/email?value=new@acme.example"
curl.exe -X POST http://localhost:5080/v1/missions/2/publish
```

Sur macOS ou Linux, écrivez `curl` au lieu de `curl.exe`.

Le premier terminal affiche (vos identifiants seront différents) :

```text
[evidence] endpoint DbContext bcc9dab7-2c0e-45d4-9c82-effdc5ef717e
[evidence] notifier DbContext fb569e41-2cfb-41c9-bcb8-fff341b16038
[evidence] email to old@acme.example: Mission published (Build landing page)
[evidence] endpoint DbContext 28c15a66-c1c0-4544-9cd7-45bcf16734cf
[evidence] notifier DbContext fb569e41-2cfb-41c9-bcb8-fff341b16038
[evidence] email to old@acme.example: Mission published (Translate product brochure)
```

Deux choses ne vont pas :

- Le `DbContext` de l'endpoint change à chaque requête, celui du notifier jamais.
- Le second e-mail part à l'ancienne adresse, alors qu'elle a été changée en base.

## 3. À vous

1. Trouvez la ligne fautive dans `Program.cs`.
2. Corrigez-la : un seul mot à changer.
3. Relancez les étapes 1 et 2.

**Réussi si :** l'API démarre en Development, les deux lignes `DbContext` d'une même requête portent le même identifiant, et le second e-mail part à `new@acme.example`.

Les missions repassent en brouillon à chaque démarrage : relancez l'API avant de rejouer les requêtes.
