<img src="assets/ephec-logo.png" alt="EPHEC" width="240">

# HireMe — labs

Code des labs du cours **Projet d'intégration de développement** (EPHEC, IN4).

HireMe est l'application fil rouge du cours : une place de marché où des clients publient
des missions et où des freelances y répondent.

Un dossier par chapitre. Dans chaque chapitre : `demos` (le code montré en cours), `labs` (les énoncés et le code de départ) et, quand elles sont publiées, `solutions`.

| Chapitre | Au programme | Démos | Labs | Solutions |
|---|---|---|---|---|
| **M01 — .NET, les fondamentaux** | Quatre labs : SOLID, un montant juste, les environnements, un bug de durée de vie | [demos](M01-dotnet-fundamentals/demos) | [labs](M01-dotnet-fundamentals/labs) | [solutions](M01-dotnet-fundamentals/solutions) |
| **M02 — Les design patterns** | Trois labs : quatre projets, une première query, `CreateMission` par le médiateur | [demos](M02-design-patterns/demos) | [labs](M02-design-patterns/labs) | — |
| **M03 — Authentification et autorisation** | Trois labs : sécuriser votre HireMe | [demos](M03-authn-authz/demos) | [labs](M03-authn-authz/labs) | — |
| **M04 — Collaborer autour du code** | Cinq labs : pull request, pipeline, environnements, Azure, package | [demos](M04-code-collaboration/demos) | [labs](M04-code-collaboration/labs) | — |

## Prérequis

- SDK .NET 10 (`dotnet --list-sdks` affiche une ligne en `10.0`)
- Visual Studio 2026 ou VS Code

## Télécharger les labs

```bash
git clone https://github.com/hchadli/hireme-labs
```

Vous l'avez déjà ? Lancez `git pull` dans le dossier avant chaque cours.

## Lancer un lab

```bash
cd M01-dotnet-fundamentals/labs/solid-refactor/HireMe.Api
dotnet run
```

## Lancer une démo

Sur les slides, l'étiquette « démo D17 » donne le début du nom du dossier :

```bash
cd M01-dotnet-fundamentals/demos/D17-routes
dotnet run
```
