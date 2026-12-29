<img src="assets/ephec-logo.png" alt="EPHEC" width="240">

# HireMe — labs

Code des labs du cours **Projet d'intégration de développement** (EPHEC, IN4).

HireMe est l'application fil rouge du cours : une place de marché où des clients publient
des missions et où des freelances y répondent.

| Dossier | Module | Lab |
|---|---|---|
| [`M01/labs`](M01/labs) | M01 — .NET, les fondamentaux | Les quatre labs : SOLID, un montant juste, les environnements, un bug de durée de vie |
| [`M01/solutions`](M01/solutions) | M01 — .NET, les fondamentaux | Les solutions des quatre labs, expliquées |
| [`M01/demos`](M01/demos) | M01 — .NET, les fondamentaux | Les démos du cours : une par slide de code, une commande chacune |
| [`M02/labs`](M02/labs) | M02 — Les design patterns | Les trois labs : quatre projets, une première query, `CreateMission` par le médiateur |
| [`M02/demos`](M02/demos) | M02 — Les design patterns | Les démos du cours, de `P01` à `P21` : une commande chacune, en couleur |
| [`M03/labs`](M03/labs) | M03 — Authentification et autorisation | Les trois labs : sécuriser votre HireMe |
| [`M03/demos`](M03/demos) | M03 — Authentification et autorisation | Les démos du cours, de `A01` à `A09` |
| [`M04/labs`](M04/labs) | M04 — Collaborer autour du code | Les cinq labs : pull request, pipeline, environnements, Azure, package |
| [`M04/demos`](M04/demos) | M04 — Collaborer autour du code | Le projet à recopier : pipelines Azure DevOps et GitHub, deux packages |

## Prérequis

- SDK .NET 10 (`dotnet --list-sdks` affiche une ligne en `10.0`)
- Visual Studio 2026 ou VS Code

## Lancer un lab

```bash
cd M01/labs/solid-refactor/HireMe.Api
dotnet run
```
