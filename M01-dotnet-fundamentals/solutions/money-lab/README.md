# Solution — MoneyLab : un montant juste, jusqu'au dernier centime

Le code de départ est dans `M01-dotnet-fundamentals/labs/money-lab`. Seul `Money.cs` change.

## Lancer la solution

```bash
cd M01-dotnet-fundamentals/solutions/money-lab/MoneyLab
dotnet run          # 12/12 OK
```

## Les étapes

| Étape | Ce qu'il faut écrire | Erreur fréquente |
|---|---|---|
| 1. Garde | Une seconde garde sur `Currency`, comme celle sur `Amount` | Vérifier la devise ailleurs que dans le `record` |
| 2. Addition | `operator +`, qui crée un nouveau `Money` | Oublier de comparer les devises |
| 3. Partage | Un calcul en centimes entiers ; le reste dit quelles parts reçoivent un centime de plus | `Amount / 3` arrondi : il manque un centime |
| 4. `switch` et LINQ | `< 100m`, `< 1000m`, `_` ; puis `GroupBy` et `Aggregate((a, b) => a + b)` | `Sum` sur les montants, qui perd la devise |
| 5. `await` | Lancer les 50 appels, puis `Task.WhenAll` ; passer le `ct` à `GetRateAsync` | Un `await` dans une boucle : 25 secondes au lieu de 0,5 |

## Réponses aux questions

| Question de l'énoncé | Réponse |
|---|---|
| Pourquoi `Amount / 3` ne suffit-il pas pour `Split` ? | 100 / 3 arrondi donne 33,33 trois fois : il manque un centime. La solution compte 10 000 centimes, en donne 3 333 à chacun, puis distribue le centime restant. |
| Pourquoi `Sum()` ne convient-il pas pour totaliser des `Money` ? | `Sum()` n'existe que pour les nombres. `Aggregate` réutilise l'opérateur `+`, donc aussi son refus de mélanger deux devises. |
| Que se passe-t-il avec un `await` dans une boucle `foreach` ? | Les 50 appels s'exécutent l'un après l'autre : 50 × 500 ms, soit 25 secondes. Avec `Task.WhenAll`, ils attendent en même temps : environ 500 ms. |
| Que devient l'annulation si le `CancellationToken` n'est pas transmis ? | Rien ne s'arrête : la conversion va jusqu'au bout et la vérification « annulé après 100 ms » échoue. |

**Le piège de l'étape 3 :** partager 0,02 EUR en 3 donnerait une part à 0, que la garde du
`record` refuse (un montant doit être positif). D'où l'exception demandée quand il n'y a pas
assez de centimes.

**L'arrondi :** `Fee()` et `ConvertAsync` arrondissent au centime avec
`MidpointRounding.AwayFromZero`. Sans cela, .NET arrondit un demi-centime vers le chiffre pair.
