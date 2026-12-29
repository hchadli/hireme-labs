<img src="assets/ephec-logo.png" alt="EPHEC" width="240">

# HireMe — labs

Code des labs du cours **Projet d'intégration de développement** (EPHEC, IN4).

HireMe est l'application fil rouge du cours : une place de marché où des clients publient
des missions et où des freelances y répondent.

| Dossier | Module | Lab |
|---|---|---|
| [`M01-solid-refactor`](M01-solid-refactor) | M01 — .NET, les fondamentaux | Repérer et corriger les violations des principes SOLID |
| [`M01-money-lab`](M01-money-lab) | M01 — .NET, les fondamentaux | Un montant juste, jusqu'au dernier centime : `record`, `switch`, LINQ et `await` |
| [`M01-environment-lab`](M01-environment-lab) | M01 — .NET, les fondamentaux | Changer d'environnement sans changer de code, puis ajouter une sonde de santé |
| [`M01-captive-dependency`](M01-captive-dependency) | M01 — .NET, les fondamentaux | Trouver et corriger un bug de durée de vie |
| [`M01-console-demos`](M01-console-demos) | M01 — .NET, les fondamentaux | Les démos du cours : une par slide de code, une commande chacune |
| [`M02-hireme-labs`](M02-hireme-labs) | M02 — Les design patterns | Les trois labs : quatre projets, une première query, `CreateMission` par le médiateur |
| [`M02-console-demos`](M02-console-demos) | M02 — Les design patterns | Les démos du cours, de `P01` à `P21` : une commande chacune, en couleur |
| [`M03-hireme-labs`](M03-hireme-labs) | M03 — Authentification et autorisation | Les trois labs : sécuriser votre HireMe |
| [`M03-console-demos`](M03-console-demos) | M03 — Authentification et autorisation | Les démos du cours, de `A01` à `A09` |
| [`M04-hireme-labs`](M04-hireme-labs) | M04 — Collaborer autour du code | Les cinq labs : pull request, pipeline, environnements, Azure, package |
| [`M04-hireme-demo`](M04-hireme-demo) | M04 — Collaborer autour du code | Le projet à recopier : pipelines Azure DevOps et GitHub, deux packages |

## Prérequis

- SDK .NET 10 (`dotnet --list-sdks` affiche une ligne en `10.0`)
- Visual Studio 2026 ou VS Code

## Lancer un lab

```bash
cd M01-solid-refactor/HireMe.Api
dotnet run
```
