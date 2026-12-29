# Lab MoneyLab — un montant juste, jusqu'au dernier centime (M01, partie 6)

À deux. Vous complétez le fichier `MoneyLab/Money.cs` ; ne changez pas `Program.cs`.

## Lancer le lab

```bash
cd M01-dotnet-fundamentals/labs/money-lab/MoneyLab
dotnet run
```

Au départ, vous voyez `1/12 OK`. **Le lab est réussi quand vous voyez `12/12 OK`.**

## Les étapes

1. **Garde :** refusez aussi toute devise autre que `EUR`, `USD` et `GBP`.
2. **Addition :** `a + b` additionne deux montants. Deux devises différentes lèvent `InvalidOperationException`.
3. **Partage :** `Split(3)` sur 100 EUR donne 33,34 + 33,33 + 33,33. Aucun centime ne se perd. S'il n'y a pas assez de centimes, `InvalidOperationException`.
4. **`switch` et LINQ :** `Fee()` prend 10 % sous 100, 5 % sous 1 000, sinon 2 %. `TotalsByCurrency` renvoie un seul `Money` par devise.
5. **`await` :** `ConvertAsync` demande un taux, qui met 500 ms à arriver, et accepte un `CancellationToken`. `ConvertAllAsync` fait 50 conversions en moins d'une seconde.

## Questions à préparer

- Pourquoi `Amount / 3` ne suffit-il pas pour `Split` ?
- Pourquoi `Sum()` ne convient-il pas directement pour totaliser des `Money` ?
- Que se passerait-il si vous écriviez `await` dans une boucle `foreach` pour les 50 conversions ?
- Que devient l'annulation si `ConvertAsync` accepte le `CancellationToken` sans le transmettre ?
