# Démos — M02 « Les design patterns »

Une démo par idée du deck M02. Chaque démo a un code qui ne change jamais, de `P01` à `P21` : c'est le début du nom de son dossier, et c'est l'étiquette « démo P07 » affichée en bas à droite des slides qu'elle prouve. Chaque démo se lance avec **une commande** et écrit elle-même la preuve : pas de second terminal, pas de base de données à installer. Dans le terminal, la sortie est en couleur, avec des dessins quand ils aident (Spectre.Console) ; ci-dessous, elle est recopiée sans les couleurs.

## Lancer une démo

```bash
cd M02-design-patterns/demos/P07-strategy
dotnet run
```

Il faut le SDK **.NET 10**. Aucune démo ne demande de base de données ni d'identifiants. La démo P02 contient quatre projets : sa commande est `dotnet run --project HireMe.Api`. La démo P15 mesure des temps : sa commande est `dotnet run -c Release`.

## Les démos

| Code | Ce que la démo montre | Dossier | Commande |
|---|---|---|---|
| P01 | Avant Clean Architecture : une seule classe fait six métiers | `P01-everything-in-one-class` | `dotnet run` |
| P02 | Clean Architecture : quatre projets, et les flèches pointent vers l’intérieur | `P02-clean-architecture` | `dotnet run --project HireMe.Api` |
| P03 | CQRS : une classe par question (query), une classe par intention (command) | `P03-cqrs` | `dotnet run` |
| P04 | Un médiateur écrit à la main, en quinze lignes | `P04-mediator-by-hand` | `dotnet run` |
| P05 | Le paquet `Mediator` et son pipeline : un log écrit une fois pour tous les cas d’usage | `P05-mediator-package` | `dotnet run` |
| P06 | Options : la configuration devient un objet typé et vérifié | `P06-options` | `dotnet run` |
| P07 | Strategy : la règle qui varie devient un objet | `P07-strategy` | `dotnet run` |
| P08 | Factory : un seul endroit décide quel objet créer | `P08-factory` | `dotnet run` |
| P09 | Decorator : ajouter un comportement autour d’un objet sans le modifier | `P09-decorator` | `dotnet run` |
| P10 | Singleton : la forme classique, et celle du conteneur | `P10-singleton` | `dotnet run` |
| P11 | Retry : réessayer en attendant de plus en plus longtemps, puis abandonner | `P11-retry` | `dotnet run` |
| P12 | Idempotence : la même demande envoyée deux fois n’a qu’un effet | `P12-idempotency` | `dotnet run` |
| P13 | BFF : un point d’entrée taillé pour un écran | `P13-bff` | `dotnet run` |
| P14 | Une file d’attente entre deux services | `P14-queue` | `dotnet run` |
| P15 | Mapper un objet vers un autre : à la main, Mapperly, Mapster, AutoMapper, TinyMapper, et le temps de chacun | `P15-mapping-benchmark` | `dotnet run -c Release` |
| P16 | MediatR : la même query, la même command et le même pipeline que P05, avec l’autre bibliothèque | `P16-mediatr-side-by-side` | `dotnet run` |
| P17 | Unit of Work : deux modifications enregistrées ensemble, ou pas du tout | `P17-unit-of-work` | `dotnet run` |
| P18 | TDD : le test d’abord, puis le code. Rouge, vert, ranger | `P18-tdd` | `dotnet run` |
| P19 | DDD : un objet protège ses règles, et l’agrégat n’a qu’une porte d’entrée | `P19-ddd` | `dotnet run` |
| P20 | Résilience : backoff, timeout, circuit breaker, fallback, et la ligne déjà fournie par Microsoft | `P20-resilience` | `dotnet run` |
| P21 | BFF : une vraie petite application, et comment son code est organisé | `P21-bff-app` | `dotnet run --project Demo` |

Les trois premiers sujets (Clean Architecture, CQRS, le médiateur) sont ceux que vous écrivez dans votre propre HireMe : l'énoncé des labs est à côté, dans `M02-design-patterns/labs`. Les autres démos sont un catalogue : relancez-les quand vous croisez le pattern.

Dans le deck, chaque slide qui a une démo porte son code en bas à droite.

## Ce que vous devez voir

### P01-everything-in-one-class

La méthode `CreateMission` lit la requête, vérifie la règle, calcule les frais, écrit le SQL, envoie l'e-mail et écrit le log. La démo affiche chaque étape, puis ce qu'il faudrait pour tester la seule règle du budget.

```text
── 1. One method, six jobs ──
1. web      : read the title and the budget from the request
2. rule     : the budget is positive
3. rule     : the platform fee is 450
4. database : INSERT INTO Missions (Title, Budget) VALUES ('Booking website', 4500)
5. e-mail   : to client@hireme.test, "Your mission is online"
6. log      : mission created

── 2. Four different subjects, glued together ──
   MissionManager.CreateMission
   ├── web       job 1
   ├── rules     jobs 2 and 3
   ├── database  job 4
   └── outside   jobs 5 and 6: e-mail, log

── 3. What it costs ──
   One method, six jobs. To test job 2 alone (the budget rule), you would also need:
   a web request, a database and an e-mail server.
   And a change to the e-mail text, the SQL or the rule all touch this same file.
```

### P02-clean-architecture

Quatre projets : `HireMe.Domain`, `HireMe.Application`, `HireMe.Infrastructure`, `HireMe.Api` (une console ici, pour tenir en une commande). Le bloc 1 lit dans les projets compilés qui référence qui. Le bloc 2 exécute le cas d'usage « lister les missions ». Le bloc 3 montre que le handler demande une interface et reçoit la classe d'Infrastructure.

```text
── The picture: every arrow points inward ──
   ┌──────────────────────────────────────────────────────────┐
   │ Api  the endpoints, starts everything                    │
   │ ↓ knows                                                  │
   │ ┌──────────────────────────────────────────────────────┐ │
   │ │ Infrastructure  storage, e-mails, other services     │ │
   │ │ ↓ knows                                              │ │
   │ │ ┌──────────────────────────────────────────────────┐ │ │
   │ │ │ Application  the use cases                       │ │ │
   │ │ │ ↓ knows                                          │ │ │
   │ │ │ ┌──────────────────────────────────────────────┐ │ │ │
   │ │ │ │ Domain  the business objects and their rules │ │ │ │
   │ │ │ └──────────────────────────────────────────────┘ │ │ │
   │ │ └──────────────────────────────────────────────────┘ │ │
   │ └──────────────────────────────────────────────────────┘ │
   └──────────────────────────────────────────────────────────┘
   No arrow leaves Domain, and no arrow points outward.

── 1. Who references whom (read from the compiled projects) ──
   HireMe.Domain          -> nothing
   HireMe.Application     -> HireMe.Domain
   HireMe.Infrastructure  -> HireMe.Application, HireMe.Domain
   HireMe.Api             -> HireMe.Application, HireMe.Domain, HireMe.Infrastructure

── 2. The use case runs without knowing how missions are stored ──
   Logo redesign (1200)
   Booking website (4500)

── 3. What the handler sees ──
   the handler asks for: IMissionRepository
   it received         : InMemoryMissionRepository
   Application declares the interface; Infrastructure provides the class.
```

### P03-cqrs

D'abord une classe de service à six méthodes. Ensuite une query, qui ne change rien, et une command, qui ajoute une mission et refuse un budget nul.

```text
── BEFORE: one service class, every use case inside ──
   MissionService has 6 public methods; each new screen adds one more.

── AFTER: two kinds of classes ──
   ╭────────────────────┬──────────────────────────┬────────────────────╮
   │                    │ Query                    │ Command            │
   ├────────────────────┼──────────────────────────┼────────────────────┤
   │ It is              │ a question               │ an intention       │
   │ Changes something? │ never                    │ always             │
   │ Returns            │ data shaped for a screen │ very little: an id │
   ╰────────────────────┴──────────────────────────┴────────────────────╯

── AFTER, a QUERY: a question. It changes nothing. ──
   Logo redesign (1200)
   Booking website (4500)
   missions in the store after the query: 2

── AFTER, a COMMAND: an intention. It changes something. ──
   created mission 3
   missions in the store after the command: 3

── The command refuses what breaks a rule ──
   refused: A budget must be positive.
```

### P04-mediator-by-hand

Un dictionnaire « type de message → handler ». L'endpoint envoie un message, le médiateur trouve qui s'en occupe. Le dernier bloc envoie un message que personne ne traite.

```text
── BEFORE: the endpoint must know every handler ──
   endpoint ──► GetMissionsHandler
   endpoint ──► CreateMissionHandler
   the endpoint holds 2 handlers today; with 30 use cases it would hold 30

── AFTER: the endpoint knows one object, the mediator ──
   endpoint ──Send(message)──► mediator ──► the handler of that message

   mediator: GetMissions -> its handler
   answer: Logo redesign, Booking website
   mediator: CreateMission -> its handler
   answer: 3 missions now

── A message nobody handles ──
   No handler for CancelMission
```

### P05-mediator-package

La même idée que P04 avec le paquet NuGet `Mediator` : les handlers sont trouvés tout seuls, la réponse est typée, et un `LoggingBehavior` entoure chaque message. Les durées affichées changent à chaque lancement.

```text
── The path of every message ──
   Send(message) ──► LoggingBehavior: before ──► the handler ──► LoggingBehavior: after ──► answer

── A query ──
   [log] start GetMissions
   [log] end   GetMissions in 1 ms
   answer: Logo redesign, Booking website

── A command ──
   [log] start CreateMission
   [log] end   CreateMission in 1 ms
   answer: 3 missions now

── What you did not write ──
   Nobody registered the two handlers by hand, and neither handler writes a log:
   the package found them, and the pipeline logged both.
```

### P06-options

L'exemple : les réglages pour envoyer un e-mail (serveur, port, expéditeur). Avec une clé en texte, une faute de frappe donne `null` sans erreur. Avec le pattern Options, .NET remplit une classe `EmailOptions` à partir de la section `Email`, et refuse un port impossible. Ensuite, les mêmes règles écrites avec FluentValidation (branchées par une petite classe `IValidateOptions`), puis trois tests unitaires qui n'ont besoin ni de fichier ni de conteneur, grâce à `Options.Create`. À la fin, un tableau résume pourquoi on préfère cette classe à une clé en texte. Aucun e-mail ne part réellement.

```text
── The settings, as written in appsettings.json ──
   ┌─ appsettings.json ────────────────┐
   │ "Email": {                        │
   │   "Host":   "smtp.hireme.test",   │
   │   "Port":   587,                  │
   │   "Sender": "noreply@hireme.test" │
   │ }                                 │
   └───────────────────────────────────┘

── BEFORE: a text key, read where it is needed ──
   settings["Email:Prot"] = null   <- a typo: no error, just nothing
   settings["Email:Port"] = "587"   <- always a text: you convert it yourself, everywhere you read it

── AFTER: a typed object, filled by .NET ──
   appsettings.json ──Bind──► EmailOptions ──Validate──► EmailSender

   email.Port = 587   (an int, not a text)
   "Welcome to HireMe" sent to amina@hireme.test through smtp.hireme.test:587, from noreply@hireme.test

── AFTER: a wrong value is refused, with a clear message ──
   refused: Email:Port must be between 1 and 65535.

── The same check, with the rules written in FluentValidation ──
   EmailOptions ──► IValidateOptions (a small bridge) ──► EmailOptionsValidator (the rules)

   refused: 'Port' must be between 1 and 65535. You entered 70000.

── Unit tests: no appsettings.json, no container ──
   GREEN  EmailSender_can_be_built_with_Options_Create
   GREEN  A_port_of_0_is_refused
   GREEN  Correct_settings_are_accepted

── So: why a class, when appsettings.json already holds the values? ──
   ╭─────────────────────┬─────────────────────────────┬─────────────────────────────╮
   │                     │ settings["Email:Port"]      │ EmailOptions                │
   ├─────────────────────┼─────────────────────────────┼─────────────────────────────┤
   │ A typo in the name  │ null, no error              │ does not compile            │
   │ The type            │ always a text               │ int, bool, ...              │
   │ An absurd value     │ found when it is used       │ refused when the app starts │
   │ Where the names are │ scattered in the code       │ in one class                │
   │ In a unit test      │ build a configuration first │ Options.Create(...)         │
   ╰─────────────────────┴─────────────────────────────┴─────────────────────────────╯
   appsettings.json stays. What changes is how the code reads it.
```

### P07-strategy

Les frais de la plateforme sur une mission de 1 000. D'abord une méthode avec un `if` par règle, ensuite une classe par règle. La dernière règle est ajoutée sans toucher au reste.

```text
── BEFORE: one method, one 'if' per rule ──
   standard      : 100
   first-mission : 50
   a fourth rule means opening this method again, and re-testing the three others

── AFTER: one class per rule, the calculator does not change ──
   FeeCalculator ──► IFeePolicy ◄── StandardFee, FirstMissionFee, ShortMissionFee

   StandardFee     : 100
   FirstMissionFee : 50
   ShortMissionFee : 25

── A new rule: a new class, nothing else touched ──
   CharityFee      : 0

── The fee on a mission of 1000, rule by rule ──
       StandardFee  ███████████████████████████████████████ 100
   FirstMissionFee  ██████████████████ 50
   ShortMissionFee  ███████ 25
        CharityFee  0
```

### P08-factory

Prévenir un freelance par e-mail ou par SMS, selon sa préférence. La fabrique choisit ; le dernier bloc demande un canal qu'elle ne connaît pas.

```text
── BEFORE: every caller decides, with its own 'if' ──
   the same choice (e-mail or SMS?) is written in 3 places: proposals, payments, reviews

── AFTER: the callers ask the factory ──
   proposals, payments, reviews ──► factory.Create(channel) ──► EmailSender or SmsSender

   e-mail to amina@hireme.test: You have a new proposal.
   SMS to +32 470 00 00 00: You have a new proposal.

── A channel the factory does not know ──
   No sender for the channel Push.
```

### P09-decorator

Le lecteur de missions seul, puis emballé dans un log, puis dans un chronomètre autour du log. La classe `MissionReader` n'est jamais modifiée.

```text
── The reader alone ──
   result: Logo redesign, Booking website

── The same reader, wrapped in a logger ──
   [log] reading the missions
   [log] 2 missions read
   result: Logo redesign, Booking website

── Wrapped twice: a timer around the logger around the reader ──
   ┌─────────────────────────────────────────────────────────┐
   │ TimingMissionReader  measures the time                  │
   │ ┌─────────────────────────────────────────────────────┐ │
   │ │ LoggingMissionReader  writes a log before and after │ │
   │ │ ┌───────────────────────────────────┐               │ │
   │ │ │ MissionReader  reads the missions │               │ │
   │ │ └───────────────────────────────────┘               │ │
   │ └─────────────────────────────────────────────────────┘ │
   └─────────────────────────────────────────────────────────┘
   [log] reading the missions
   [log] 2 missions read
   [time] more than 100 ms: True
   result: Logo redesign, Booking website

── What did not change ──
   MissionReader was never modified. The caller still sees an IMissionReader.
```

### P10-singleton

La forme de 1994 (constructeur privé, propriété statique), puis `AddSingleton`. Le dernier bloc remplace l'objet par un faux, comme le ferait un test.

```text
── The classic way: the class guards its own single instance ──
   same object: True, count: 2
   every class that writes 'MissionCounter.Instance' is tied to this exact class

── Today's way: the container keeps the single instance ──
   same object: True, count: 2

── In a test: swap it in one line ──
   the test receives: FakeCounter

── Side by side ──
   ╭───────────────────────┬───────────────────┬──────────────╮
   │                       │ Classic Singleton │ AddSingleton │
   ├───────────────────────┼───────────────────┼──────────────┤
   │ Only one instance     │ yes               │ yes          │
   │ Who decides           │ the class itself  │ Program.cs   │
   │ Replaceable in a test │ no                │ yes          │
   ╰───────────────────────┴───────────────────┴──────────────╯
```

### P11-retry

Un service qui échoue deux fois puis répond. Sans retry, l'utilisateur voit l'erreur ; avec, le troisième appel réussit. Le dernier bloc montre l'abandon quand le service reste en panne. Bibliothèque : Polly.

```text
── WITHOUT retry: one failure and the user sees an error ──
   call 1
   error shown to the user: The exchange rate service did not answer.

── WITH retry: up to 3 more attempts, waiting longer each time ──
   call ✗ ──wait 200 ms──► call ✗ ──wait 400 ms──► call ✓

   call 1
   failed, waiting 200 ms before a new attempt
   call 2
   failed, waiting 400 ms before a new attempt
   call 3
   rate received: 1.08, after 3 calls

── WITH retry, but the service stays down: it gives up ──
   call 1
   failed, waiting 200 ms before a new attempt
   call 2
   failed, waiting 400 ms before a new attempt
   call 3
   failed, waiting 800 ms before a new attempt
   call 4
   gave up after 4 calls: now the user gets a clear error
```

### P12-idempotency

Sans clé, deux envois créent deux propositions. Avec une clé d'idempotence, le second envoi ne crée rien et reçoit la même réponse. Une nouvelle action a une nouvelle clé.

```text
── WITHOUT a key: the network was slow, the app sent the request again ──
   app ──request──► server   (the answer is lost on the way back)
   app ──same request again──► server

   proposal 1 saved
   proposal 2 saved
   proposals saved: 2   <- the freelancer applied twice

── WITH a key: the app sends the same key with both attempts ──
   app ──request + key 3f2a-91c7──► server: saved, key remembered
   app ──request + key 3f2a-91c7──► server: key known, same answer, nothing saved

   proposal 1 saved
   key 3f2a-91c7 already handled: nothing saved, same answer returned
   proposals saved: 1
   both attempts received the same answer: proposal 1 and proposal 1

── A new click is a new key: a real second proposal is still possible ──
   proposal 2 saved
   proposals saved: 2
```

### P13-bff

Un écran de téléphone qui affiche trois valeurs. Sans BFF : trois appels et tous les champs. Avec : un appel et un petit objet. Les trois services sont des classes dans le même programme ; les tailles sont celles du JSON produit.

```text
── WITHOUT a BFF: the phone calls three services itself ──
   phone  (slow mobile network)
   ├── call 1 ──► MissionService
   ├── call 2 ──► FreelancerService
   └── call 3 ──► ReviewService
   calls made by the phone : 3
   data received           : 696 bytes, to display 3 values

── WITH a BFF: the phone calls one endpoint, made for this screen ──
   phone  (slow mobile network)
   └── call 1 ──► BFF  (inside the data centre: fast network)
       ├── MissionService
       ├── FreelancerService
       └── ReviewService
   calls made by the phone : 1
   data received           : 86 bytes
   the screen              : Booking website | Amina Haddad | 4.7/5
   calls made by the BFF   : 3   (server to server: fast, and invisible to the phone)
```

### P14-queue

Vingt propositions à annoncer par e-mail, 50 ms chacune. Sans file, l'expéditeur attend ; avec une file, il dépose et repart, et rien n'est perdu. La file est en mémoire (`Channel`) ; la ligne « handled so far » peut afficher 0 ou 1 selon la machine.

```text
── WITHOUT a queue: the sender calls the slow service and waits each time ──
   sender ──call, wait, call, wait...──► slow e-mail service
   the sender was busy for about 1000 ms

── WITH a queue: the sender drops the messages and leaves ──
   sender ──20 messages, at once──► ▐ queue ▌ ──one at a time──► slow e-mail service
   the sender was busy for less than 50 ms: True
   handled so far: 0 of 20   <- the receiver is still working
   the receiver finished after about 1000 ms
   handled: 20 of 20, lost: 0
```

### P15-mapping-benchmark

Copier une `Mission` dans un `MissionSummary` de cinq façons, puis mesurer 2 millions de copies pour chacune (le meilleur de 7 tours). Lancez en Release. Les temps changent d'une machine à l'autre ; l'ordre reste le même.

```text
── 1. The same result, five ways ──
   Mission (4 fields, one is private) ──map──► MissionSummary (3 fields, for the screen)

   by hand   : 7 | Booking website | 4500
   Mapperly  : 7 | Booking website | 4500
   Mapster   : 7 | Booking website | 4500
   AutoMapper: 7 | Booking website | 4500
   TinyMapper: 7 | Booking website | 4500

── 2. Time for 2,000,000 mappings, best of 7 rounds ──
   by hand   :     13 ms   the reference
   Mapperly  :     13 ms   1.0 x by hand
   Mapster   :     43 ms   3.3 x by hand
   AutoMapper:    116 ms   9.0 x by hand
   TinyMapper:     33 ms   2.5 x by hand

── 3. The same times, as a picture (milliseconds: shorter is faster) ──
      by hand  ██ 13
     Mapperly  ██ 13
      Mapster  ██████████████ 43
   TinyMapper  ██████████ 33
   AutoMapper  ████████████████████████████████████████████ 116

── 4. What it means ──
   One screen maps about 20 objects: even the slowest takes far less than a millisecond.
   Choose for safety: Mapperly reports a forgotten field while the project compiles.
```

### P16-mediatr-side-by-side

MediatR est la bibliothèque que vous croiserez dans beaucoup de projets existants. Le code est celui de P05, avec ses mots à elle : `IRequest`, `IRequestHandler`, `Task`. La sortie est la même. Ce cours utilise le paquet `Mediator` ; cette démo sert à savoir lire l'autre.

```text
── A query ──
   [log] start GetMissions
   [log] end   GetMissions
   answer: Logo redesign, Booking website

── A command ──
   [log] start CreateMission
   [log] end   CreateMission
   answer: 3 missions now

── Same idea as P05, other words ──
   ╭─────────────────────┬────────────────────────────┬──────────────────────────╮
   │                     │ MediatR                    │ Mediator (this course)   │
   ├─────────────────────┼────────────────────────────┼──────────────────────────┤
   │ The message         │ IRequest<T> for everything │ IQuery<T> or ICommand<T> │
   │ The handler returns │ Task<T>                    │ ValueTask<T>             │
   │ Handlers are found  │ when the app starts        │ while it compiles        │
   ╰─────────────────────┴────────────────────────────┴──────────────────────────╯
```

### P17-unit-of-work

Accepter une proposition demande deux modifications : la mission passe à `InProgress` et un paiement est réservé. Trois histoires : un enregistrement par modification (la moitié du travail reste), un seul enregistrement refusé (rien ne reste), un seul enregistrement accepté. La base est SQLite, en mémoire : rien à installer.

```text
── Accepting a proposal means two changes ──
   change 1: the mission becomes InProgress
   change 2: a payment is reserved   (the database refuses a payment of 0 or less)

── 1. WITHOUT a unit of work: one save per change, and the second one fails ──
   change 1 ──save──► database      change 2 ──save refused──► database
   change 1 saved: the mission is InProgress
   change 2 refused by the database: a payment must be positive
   in the database: mission InProgress, payments 0   <- half of the work was saved

── 2. WITH a unit of work: both changes, then ONE save ──
   change 1 + change 2 ──one save, refused──► database: nothing changes
   the save is refused: a payment must be positive
   in the database: mission Open, payments 0   <- nothing was saved: the mission is untouched

── 3. WITH a unit of work, and a correct payment ──
   change 1 + change 2 ──one save──► database: both are stored
   one save, two changes
   in the database: mission InProgress, payments 1   <- both were saved together

── The three stories, side by side ──
   ╭────────────────────────┬─────────────────────────┬──────────┬────────────────────────────────────╮
   │                        │ Mission in the database │ Payments │ Verdict                            │
   ├────────────────────────┼─────────────────────────┼──────────┼────────────────────────────────────┤
   │ 1. one save per change │ InProgress              │ 0        │ half done: started, but no payment │
   │ 2. one save, refused   │ Open                    │ 0        │ all or nothing: nothing            │
   │ 3. one save, accepted  │ InProgress              │ 1        │ all or nothing: all                │
   ╰────────────────────────┴─────────────────────────┴──────────┴────────────────────────────────────╯
```

### P18-tdd

Les mêmes tests sont lancés sur le code tel qu'il était à chaque étape : pas encore écrit (rouge), le plus simple (vert), une nouvelle règle arrive (rouge), puis vert, puis rangé. Les vérifications sont de vraies assertions xUnit.

```text
── The loop ──
   RED a failing test ──► GREEN the simplest code ──► TIDY UP cleaner code, same tests ──► and again

── Step 1. RED: the test is written, the code is not ──
   RED    A_standard_mission_pays_10_percent: the code is not written yet

── Step 2. GREEN: the simplest code that makes it pass ──
   GREEN  A_standard_mission_pays_10_percent

── Step 3. RED again: a new rule arrives, so a new test comes first ──
   GREEN  A_standard_mission_pays_10_percent
   RED    A_first_mission_pays_5_percent: Expected: 50, Actual: 100.00

── Step 4. GREEN: just enough code for the new rule ──
   GREEN  A_standard_mission_pays_10_percent
   GREEN  A_first_mission_pays_5_percent

── Step 5. TIDY UP: names instead of numbers. The tests prove nothing broke. ──
   GREEN  A_standard_mission_pays_10_percent
   GREEN  A_first_mission_pays_5_percent
```

### P19-ddd

D'abord le modèle anémique : avec des `set` publics, un budget négatif et deux propositions acceptées passent sans erreur. Puis la même mission avec `private set` et une méthode par raison de changer. L'agrégat (la mission et ses propositions) est dessiné avant et après `mission.Accept(2)`. Enfin un événement du domaine, et la différence entre entité et objet-valeur.

```text
── 1. ANEMIC: public set everywhere, anyone can break the rules ──
   mission.Budget = -50;            accepted: the budget is now -50
   proposal.Status = "Accepted";    accepted twice: 2 freelancers hired for one mission

── 2. WITH DDD: private set, and one method per reason to change ──
   mission.Budget = -50;            does not compile: error CS0272, the set is private
   mission.ChangeBudget(-50);       refused: A budget must be positive.
   mission.ChangeBudget(5000);      done: the budget is now 5000

── 3. The AGGREGATE: the Mission and its proposals, one way in ──
   the rest of the code ──mission.Accept(2)──► Mission ──► its proposals
   nobody changes a proposal directly: the Mission is the root, it checks the rules

   before:
   ┌─ aggregate ────────────────────────────────────────────────────┐
   │ Mission 7 "Booking website"  budget 5000  status Open          │
   │ ├── Proposal 1  Amina  4800  Pending                           │
   │ ├── Proposal 2  Lucas  4500  Pending                           │
   │ └── Proposal 3  Sofia  5000  Pending                           │
   └────────────────────────────────────────────────────────────────┘
   after mission.Accept(2): one call, four changes, all consistent
   ┌─ aggregate ────────────────────────────────────────────────────┐
   │ Mission 7 "Booking website"  budget 5000  status InProgress    │
   │ ├── Proposal 1  Amina  4800  Rejected                          │
   │ ├── Proposal 2  Lucas  4500  Accepted                          │
   │ └── Proposal 3  Sofia  5000  Rejected                          │
   └────────────────────────────────────────────────────────────────┘
   mission.Accept(3);               refused: This mission has already accepted a proposal.

── 4. A DOMAIN EVENT: the Mission says what happened, in the past tense ──
   ProposalAccepted { MissionId = 7, ProposalId = 2 }
   another part of the code can react (send an e-mail) without the Mission knowing it

── 5. ENTITY or VALUE OBJECT: how do you know two objects are 'the same'? ──
   ╭──────────────┬───────────────────┬───────────────────────────────────────┬──────────────────╮
   │              │ Compared by       │ Example                               │ The same?        │
   ├──────────────┼───────────────────┼───────────────────────────────────────┼──────────────────┤
   │ Entity       │ its identity (Id) │ Mission 1 "Logo" and Mission 2 "Logo" │ no: two missions │
   │ Value Object │ its value         │ Money(100, EUR) and Money(100, EUR)   │ yes: one amount  │
   ╰──────────────┴───────────────────┴───────────────────────────────────────┴──────────────────╯
```

### P20-resilience

La suite de P11. D'abord les façons d'attendre entre deux essais (constant, linéaire, exponentiel, avec jitter), dessinées. Puis le timeout, le circuit breaker (ses trois états, et huit appels dont deux refusés sans déranger le service), et le fallback. Enfin `AddStandardResilienceHandler`, du paquet `Microsoft.Extensions.Http.Resilience` construit sur Polly : ses réglages par défaut, et un vrai `HttpClient` qui réessaie tout seul face à un faux serveur. Les deux lignes « client A » et « client B » sont aléatoires : elles changent à chaque lancement. Durée : environ 5 secondes.

```text
── The four mechanisms ──
   ╭─────────────────┬────────────────────────────────────┬────────────────────────────────────────────────╮
   │ Mechanism       │ The problem                        │ What it does                                   │
   ├─────────────────┼────────────────────────────────────┼────────────────────────────────────────────────┤
   │ Retry + backoff │ a failure that lasts a second      │ tries again; the backoff says how long to wait │
   │ Timeout         │ a service that never answers       │ stops waiting after a limit                    │
   │ Circuit breaker │ a service that is down for minutes │ stops calling it for a while                   │
   │ Fallback        │ no answer at all                   │ gives a replacement answer                     │
   ╰─────────────────┴────────────────────────────────────┴────────────────────────────────────────────────╯

── 1. RETRY, and how long to wait between attempts: the BACKOFF ──
   ✗ = an attempt that fails      █ = 50 ms of waiting      (4 retries, read from Polly)

   Constant     ✗█✗█✗█✗█✗   50, 50, 50, 50 ms: always the same wait
   Linear       ✗█✗██✗███✗████✗   50, 100, 150, 200 ms: a little longer each time
   Exponential  ✗█✗██✗████✗████████✗   50, 100, 200, 400 ms: twice as long each time

   Exponential + jitter: a random part is added, so 1000 clients do not all retry at the same instant.
   client A     ✗█✗█✗██✗██████✗   32, 53, 91, 322 ms: random: changes on every run
   client B     ✗█✗█✗███✗█████✗   51, 25, 159, 250 ms: random: changes on every run

── 2. TIMEOUT: stop waiting ──
   call ──► the service takes 5 seconds...   limit: 300 ms ──► give up

   gave up after 300 ms: the user is not left waiting 5 seconds

── 3. CIRCUIT BREAKER: stop calling a service that is down ──
   CLOSED ──too many failures──► OPEN ──after a pause──► HALF-OPEN ──one call works──► CLOSED
   ╭───────────┬────────────────────────────────────────────┬────────────────────────────────────────╮
   │ State     │ What happens to a call                     │ It leaves this state when              │
   ├───────────┼────────────────────────────────────────────┼────────────────────────────────────────┤
   │ CLOSED    │ it passes                                  │ too many calls fail                    │
   │ OPEN      │ refused at once: the service is not called │ the pause is over                      │
   │ HALF-OPEN │ one test call passes                       │ it works: CLOSED. It fails: OPEN again │
   ╰───────────┴────────────────────────────────────────────┴────────────────────────────────────────╯
   call 1: the service was called, and failed
   call 2: the service was called, and failed
   call 3: the service was called, and failed
   call 4: the service was called, and failed
      too many failures: the circuit is now OPEN, the service gets a rest
   call 5: refused at once, the service was not called
   call 6: refused at once, the service was not called
   ... 1.2 seconds pass, and the service is repaired ...
   call 7: the service answered 1.08
      the pause was over: the circuit was HALF-OPEN, this call was the test
      the test worked: the circuit is CLOSED again
   call 8: the service answered 1.08
   8 calls asked, 6 reached the service: the 2 others were refused without disturbing it

── 4. FALLBACK: a replacement answer ──
   call ──► the service is down ──► answer with yesterday's rate

   rate used: 1.07   <- not today's rate, but the page is displayed

── 5. ALREADY IN .NET: one line on an HttpClient ──
   services.AddHttpClient("rates").AddStandardResilienceHandler();
   package Microsoft.Extensions.Http.Resilience, written by Microsoft, built on Polly

   what the line installs around every call, from the outside in:
   your call
   └── rate limiter     not too many calls at the same time
       └── total timeout    30 s for everything, retries included
           └── retry            3 more attempts, Exponential wait starting at 2 s
               └── circuit breaker  opens at 10 % of failures, for 5 s
                   └── attempt timeout  10 s for one attempt
                       └── the other service
   these numbers are read from the package: they are its default settings

   the code made 1 call and received 200 OK
   the server was called 3 times: the 2 failures were retried without one line of our own
```

### P21-bff-app

La suite de P13, avec de vrais appels HTTP. Six projets : trois services (`Missions.Api`, `Freelancers.Api`, `Reviews.Api`), deux BFF (`Mobile.Bff` pour le téléphone, `Web.Bff` pour le site) et `Demo`, qui démarre les cinq autres et joue le téléphone puis le navigateur. Un BFF n'a aucune référence de projet vers les services : il ne connaît que leurs adresses. Dans un terminal, le programme attend à la fin : les applications tournent encore et vous pouvez ouvrir `http://localhost:5200/mobile/missions/7` dans un navigateur ; Entrée pour arrêter. Ports utilisés : 5101, 5102, 5103, 5200, 5300.

```text
── How the solution is organised: one project per application ──
   P21-bff-app
   ├── Mobile.Bff       http://localhost:5200   the backend of the mobile app: 1 endpoint per screen
   ├── Web.Bff          http://localhost:5300   the backend of the website: other screens, other shapes
   ├── Missions.Api     http://localhost:5101   a service: complete missions
   ├── Freelancers.Api  http://localhost:5102   a service: complete freelancers
   ├── Reviews.Api      http://localhost:5103   a service: complete reviews
   └── Demo             this program: it starts the five others and plays the phone

── Who calls whom ──
   phone
   └── Mobile.Bff  /mobile/missions/7
       ├── Missions.Api     /v1/missions/7
       ├── Freelancers.Api  /v1/freelancers/3
       └── Reviews.Api      /v1/freelancers/3/reviews
   browser
   └── Web.Bff  /web/missions/7
       └── the same three services
   A BFF has no project reference to a service: it only knows an address, and speaks HTTP.

── WITHOUT a BFF: the phone calls the three services itself ──
   GET http://localhost:5101/v1/missions/7   211 bytes
   GET http://localhost:5102/v1/freelancers/3   192 bytes
   GET http://localhost:5103/v1/freelancers/3/reviews   288 bytes
   calls made by the phone : 3
   data received           : 691 bytes, to display 3 values

── WITH the mobile BFF: one call, one small answer ──
   GET /mobile/missions/7
   {"missionTitle":"Booking website","freelancerName":"Amina Haddad","averageRating":4.7}
   calls made by the phone : 1
   data received           : 86 bytes
   calls received by the services: Missions 1, Freelancers 1, Reviews 1   (made by the BFF, server to server)

── WITH the web BFF: the same services, another shape for another screen ──
   GET /web/missions/7
   fields for the phone   : 3   missionTitle, freelancerName, averageRating
   fields for the website : 9   title, description, budget, status, the freelancer, the rating, and every
review
   data received          : 478 bytes
   Each frontend has its own backend: the website can change without touching the mobile app.
```
