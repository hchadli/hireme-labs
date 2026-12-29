# Labs — M04 « Collaborer autour du code »

Cinq labs, dans **votre** HireMe, sur **votre** Azure DevOps. À la fin, chaque modification de HireMe est relue, compilée, testée, puis passe par quatre environnements.

**Rien n'est envoyé dans Azure dans ce chapitre.** Les déploiements sont simulés : le pipeline affiche ce qu'il ferait. Le vrai déploiement arrive au chapitre Azure.

Tous les fichiers à recopier sont dans le dossier `M04-code-collaboration/demos` : gardez-le ouvert à côté.

| Lab | Durée | Vous obtenez |
|---|---|---|
| 1. Pull request, à deux | 20 min | un conflit résolu et une relecture |
| 2. Premier pipeline | 25 min | un test rouge bloque la fusion |
| 3. Quatre environnements | 25 min | dev → tst → acc → prd |
| 4. Connexion à Azure | 15 min | un pipeline reconnu par Azure, sans mot de passe |
| 5. Échange de packages | 30 min | le package de votre voisin dans votre HireMe |

---

## Lab 1 — Pull request, à deux (20 min)

**But :** modifier la même ligne à deux, et s'en sortir proprement.

Travaillez dans le repository de l'un de vous deux (**A**). L'autre est **B**.

1. **A invite B.** *Organization settings* → *Users* → *Add users* : l'adresse EPHEC de B, *Access level* `Basic`, projet `HireMe`, groupe *Project Contributors*. B clone le repository.
2. **Chacun crée sa branche**, à partir de `main` à jour :

   ```bash
   git switch main
   git pull
   git switch -c feature/mon-changement
   ```

3. **Changez tous les deux la même ligne**, par exemple le titre de la première mission : A change le titre, B change le budget.
4. Envoyez votre branche :

   ```bash
   git add .
   git commit -m "feat: change the first mission"
   git push -u origin feature/mon-changement
   ```

5. **Ouvrez chacun une pull request** vers `main` : *Repos* → *Pull requests* → *New pull request*. Ajoutez l'autre comme *Reviewer*.
6. **Relisez** celle de l'autre : onglet *Files*, au moins un commentaire, puis *Approve*.
7. **A termine la sienne** : *Complete*. Celle de B affiche maintenant **1 merge conflict**.
8. **B résout le conflit sur son PC :**

   ```bash
   git fetch
   git merge origin/main
   ```

   Ouvrez le fichier. Git a gardé les deux versions :

   ```text
   <<<<<<< HEAD
   votre version
   =======
   la version de main
   >>>>>>> origin/main
   ```

   Écrivez la ligne finale, **avec les deux changements**, et supprimez les trois lignes de repères. Puis :

   ```bash
   dotnet build
   git add .
   git commit -m "fix: keep both changes"
   git push
   ```

9. A approuve, B termine sa pull request.

**Réussi si :** `main` contient le titre de A **et** le budget de B.

---

## Lab 2 — Premier pipeline (25 min)

**But :** à chaque pull request, HireMe est compilé et testé. Un test rouge bloque la fusion.

Chacun travaille maintenant dans son propre repository.

### 1. Un projet de tests

```bash
git switch main
git pull
git switch -c feature/pipeline
dotnet new xunit -n HireMe.Tests -f net10.0
dotnet sln add HireMe.Tests
dotnet add HireMe.Tests reference HireMe.Domain
```

Remplacez `UnitTest1.cs` par `MissionTests.cs`, à recopier depuis `M04-code-collaboration/demos/HireMe.Tests`.

Votre `Mission` a un quatrième paramètre depuis le chapitre 3 ? Ajoutez `"clara"` à la fin de chaque `new Mission(...)`.

```bash
dotnet test
```

### 2. Le pipeline

Créez `azure-pipelines.yml` à la racine du repository. Recopiez celui de `M04-code-collaboration/demos`, **sans les quatre blocs `- template:`** de la fin : ils arrivent au lab 3.

Envoyez votre branche, ouvrez une pull request et terminez-la. Puis :

*Pipelines* → *New pipeline* → *Azure Repos Git* → `HireMe` → *Existing Azure Pipelines YAML file* → `/azure-pipelines.yml` → *Run*.

### 3. Protégez `main`

*Project settings* → *Repositories* → `HireMe` → *Policies* → *Branch Policies* → `main` :

- *Require a minimum number of reviewers* : **1**. Vous êtes seul ? Cochez *Allow requestors to approve their own changes*.
- *Build Validation* → **+** → votre pipeline → *Required*.

### 4. Cassez une règle

Dans une nouvelle branche, remplacez `budget <= 0` par `budget < 0` dans `Mission.cs`, puis ouvrez une pull request.

**Réussi si :** la pull request affiche **1 required check failed**, et l'onglet *Tests* du pipeline donne le nom du test qui échoue. Remettez `<=`, faites un push : tout redevient vert.

---

## Lab 3 — Quatre environnements (25 min)

**But :** le même package passe par dev, tst, acc et prd, avec des réglages différents.

1. **Les variables.** *Pipelines* → *Library* → *+ Variable group*. Créez `hireme-dev` avec trois variables, puis *Clone* pour `hireme-tst`, `hireme-acc` et `hireme-prd` :

   | | dev | tst | acc | prd |
   |---|---|---|---|---|
   | `AppUrl` | `https://hireme-dev.example` | `…-tst…` | `…-acc…` | `…-prd…` |
   | `LogLevel` | `Debug` | `Information` | `Warning` | `Warning` |
   | `DbPassword` 🔒 | inventé | inventé | inventé | inventé |

   Pour `DbPassword`, cliquez sur le **cadenas**. N'utilisez jamais un vrai mot de passe. Après un *Clone*, retapez les secrets : ils ne sont pas copiés.

2. **Les environnements.** *Pipelines* → *Environments* → *New environment* : `hireme-dev`, `hireme-tst`, `hireme-acc`, `hireme-prd`, ressource *None*.
3. **Les approbations.** Dans `hireme-acc` puis `hireme-prd` : *Approvals and checks* → **+** → *Approvals* → vous-même.
4. **Le pipeline.** Dans une nouvelle branche, ajoutez `pipelines/deploy.yml` et les quatre blocs `- template:` à la fin de `azure-pipelines.yml`. Pull request, fusion.
5. **Le premier passage** s'arrête sur **Permission needed** : *View* → *Permit*, deux fois par environnement. C'est demandé une seule fois.
6. Approuvez acc, puis prd.

**Réussi si :** les quatre journaux affichent le **même** code après `Package`, une adresse différente, et `Password : ***`.

---

## Lab 4 — La connexion à Azure (15 min)

**But :** Azure reconnaît votre pipeline. Le chapitre Azure partira de là.

Il vous faut votre abonnement *Azure for Students*.

1. Dans le [portail Azure](https://portal.azure.com) : *Resource groups* → *Create* → `rg-hireme-dev`.
2. Dans Azure DevOps : *Project settings* → *Service connections* → *Create service connection* → *Azure Resource Manager* → *Next*.
3. Gardez *App registration (automatic)* et *Workload identity federation*. Puis :
   - *Resource group* : **`rg-hireme-dev`**. Vérifiez bien : un autre groupe est parfois déjà choisi.
   - *Service Connection Name* : `sc-hireme-dev`.
   - *Grant access permission to all pipelines* : **décoché**.
4. Recopiez `pipelines/check-azure.yml`, remplacez `rg-ephec-dev` par `rg-hireme-dev`, et créez un pipeline à partir de ce fichier.
5. Lancez-le, puis *View* → *Permit*.

**Réussi si :** le journal affiche le nom et la région de votre groupe. Rien n'a été créé, et aucun mot de passe n'a été écrit.

---

## Lab 5 — L'échange de packages (30 min, en classe ou à la maison)

**But :** votre HireMe utilise le package de votre voisin.

| | Étudiant 1 | Étudiant 2 |
|---|---|---|
| Package | `HireMe.CompanyNumber.<login>` | `HireMe.PaymentReference.<login>` |
| Ce qu'il fait | vérifie un numéro d'entreprise belge | crée la communication structurée d'un paiement |

`<login>` est le début de votre adresse EPHEC, par exemple `hchadli`. Pas de voisin ? Faites les deux.

### 1. Votre feed

*Artifacts* → *Create Feed* → nom `hireme-packages`, et gardez les autres choix.

Puis donnez au pipeline le droit de publier : ⚙ *Feed settings* → *Permissions* → cochez **HireMe Build Service** → *Edit* → **Feed Publisher (Contributor)**.

### 2. Votre package

1. Recopiez vos deux dossiers depuis `M04-code-collaboration/demos/libs` dans un dossier `libs` de votre repository. N'appelez pas ce dossier `packages` : le `.gitignore` de .NET l'ignore.
2. Dans le `.csproj` : votre login dans `PackageId`, votre nom dans `Authors`. Remplacez `icon.png` par la vôtre (PNG, 128 × 128).
3. Recopiez `pipelines/package.yml`. Changez l'adresse du feed (*Connect to Feed* → *NuGet.exe* la donne) et le nom du package.
4. Pull request, fusion, puis créez le pipeline à partir de ce fichier.

**Vérifiez :** version `1.0.0` dans *Artifacts*.

### 3. Le package du voisin

Travaillez sur une branche, `feature/neighbour-package`, et **ne la fusionnez pas** : votre pipeline n'a pas accès au feed de votre voisin, il deviendrait rouge.

NuGet ne connaît que nuget.org : il faut lui donner l'adresse du feed.

1. Votre voisin vous donne l'adresse de son feed : *Artifacts* → *Connect to Feed* → *NuGet.exe*, la valeur qui finit par `/nuget/v3/index.json`.
2. Dans Visual Studio : *Tools* → *Options* → *NuGet Package Manager* → *Sources* → **+** : nom `feed-voisin`, puis l'adresse. Visual Studio l'écrit dans le `NuGet.Config` de votre PC ; votre repository ne change pas.
3. Clic droit sur `HireMe.Domain` → *Manage NuGet Packages* → en haut à droite, **Package source** : `feed-voisin` → *Browse* → *Install*. Connectez-vous avec votre compte EPHEC si une fenêtre s'ouvre.
4. Utilisez-le :

   ```csharp
   using HireMe.CompanyNumber;
   using HireMe.PaymentReference;

   bool valid = CompanyNumbers.IsValid("BE 0123.456.749"); // true
   string reference = PaymentReferences.Create(42);        // +++000/0000/04242+++
   ```

### 4. La version suivante

Ajoutez une méthode à votre package et un test. Laissez d'abord la version à `1.0.0` et publiez : le feed **refuse**. Passez à `1.1.0` : Visual Studio propose la mise à jour à votre voisin.

**Réussi si :** votre HireMe utilise la version `1.1.0` du package de votre voisin.

**Après le lab :** *Tools* → *Options* → *NuGet Package Manager* → *Sources*, décochez `feed-voisin`, puis revenez sur `main`. Sinon, NuGet interroge aussi ce feed pour tous vos autres projets, et `dotnet restore` peut échouer avec une erreur `401`.

---

## Ça ne marche pas ?

| Vous voyez | Pourquoi | Que faire |
|---|---|---|
| *Permission needed* | premier usage d'une ressource par ce pipeline | *View* → *Permit* |
| Le pipeline reste en attente | un seul travail à la fois, gratuitement | attendez la fin du précédent |
| *The subscription … doesn't exist in cloud 'AzureCloud'* | la connexion vient d'être créée | attendez une minute, relancez |
| `403` … *You need to have 'AddPackage'* | le pipeline ne peut pas publier | rôle *Feed Publisher* (lab 5, étape 1) |
| `409` … *The feed already contains* | cette version existe déjà | augmentez `<Version>` |
| `401` avec `dotnet add package` | la ligne de commande n'est pas connectée au feed | passez par Visual Studio |
| Le package du voisin n'apparaît pas | Visual Studio cherche dans une autre source | choisissez sa source en haut à droite ; ne recopiez pas le `nuget.config` de la démo dans votre HireMe : il cache les autres sources |
| L'icône du package n'apparaît pas | dans un feed privé, l'image demande une connexion | installez le package, puis rouvrez la fenêtre |
| *The feed name is currently reserved* | un feed de ce nom vient d'être supprimé | choisissez un autre nom |
