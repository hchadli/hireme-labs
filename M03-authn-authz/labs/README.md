# M03 — Sécuriser votre HireMe

Trois labs. Vous partez de **votre** HireMe, tel que vous l'avez laissé à la fin du chapitre 2 (quatre projets, un médiateur). À la fin, plus personne n'y entre sans token.

Les démos du cours sont dans `M03-authn-authz/demos` : chaque lab dit laquelle regarder si vous êtes bloqué.

---

## Lab 1 — Fermer la porte (15 min)

**But :** votre API refuse tout appel sans token, sauf `/health`.

1. Dans `HireMe.Api`, ajoutez le package `Microsoft.AspNetCore.Authentication.JwtBearer` (version 10.x).
2. Dans `Program.cs`, avant `builder.Build()` :
   ```csharp
   builder.Services.AddAuthentication().AddJwtBearer(options =>
   {
       options.MapInboundClaims = false;
       options.TokenValidationParameters.RoleClaimType = "roles";
   });
   builder.Services.AddAuthorizationBuilder()
       .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
   ```
3. Après `builder.Build()` : `app.UseAuthentication();` puis `app.UseAuthorization();`.
4. Sur `/health` : `.AllowAnonymous()`.
5. Fabriquez un token de test, dans le dossier `HireMe.Api` :
   ```bash
   dotnet user-jwts create --name clara --audience hireme-api --claim "roles=Client" --claim "scp=Missions.Read Missions.Write"
   ```
   L'outil écrit l'émetteur et l'audience dans `appsettings.Development.json`. Ouvrez ce fichier et lisez-le.

**Vous avez réussi si :**

| Appel | Réponse |
|-------|---------|
| `GET /health`, sans token | 200 |
| `GET /v1/missions`, sans token | 401 |
| `GET /v1/missions`, avec le token | 200 |

**401 alors que vous envoyez un token ?** La réponse dit pourquoi : lisez son en-tête `WWW-Authenticate`.

- `Bearer` tout seul : aucun token n'est arrivé. Dans Scalar, collez le token sans le mot `Bearer`.
- `The signature key was not found` : le token vient d'un autre projet. Chaque projet a sa propre clé : créez le token dans le dossier de l'API que vous appelez.
- Autre message : le token a été abîmé pendant le copier-coller. Ajoutez `-o token | clip` à la commande pour le copier sans retour à la ligne.

Bloqué ? Démo `A02-unauthorized-or-forbidden`.

---

## Lab 2 — Qui a le droit de quoi (25 min)

**But :** trois règles nommées, et la règle de propriété.

1. Créez une classe `Policies` avec trois constantes : `CanReadMissions`, `CanPublishMissions`, `AdminOnly`.
2. Déclarez les trois policies (lire : scope `Missions.Read` ; publier : rôle `Client` **et** scope `Missions.Write` ; admin : rôle `Admin`).
3. Posez `.RequireAuthorization(Policies.…)` sur chaque endpoint.
4. Dans `HireMe.Application`, créez l'interface `ICurrentUser` (`Id`, `IsAdmin`). Dans `HireMe.Api`, sa classe `CurrentUser`, qui lit le claim `sub`.
5. Une mission retient son propriétaire : `OwnerId`, rempli par le handler de `CreateMission` avec `currentUser.Id`.
6. Nouveau cas d'usage `ChangeBudget` : il refuse si la mission n'est pas à l'appelant (sauf pour un admin). L'endpoint `PUT /v1/missions/{id}/budget` répond alors 403.

Fabriquez trois tokens : `clara` (Client), `karim` (Client), `lucas` (Freelancer).

**Vous avez réussi si :**

| Qui | Appel | Réponse |
|-----|-------|---------|
| lucas | `POST /v1/missions` | 403 |
| clara | `POST /v1/missions` | 201 |
| karim | `PUT /v1/missions/{id de la mission de clara}/budget` | 403 |
| clara | le même appel | 204 |

Bloqué ? Démos `A03-roles-scopes-policies` et `A04-ownership`.

---

## Lab final — Entra ID et Scalar (25 min)

**But :** votre API fait confiance à Entra ID, et vous vous connectez depuis sa documentation.

Vous travaillez dans le répertoire Entra du cours, avec votre compte de l'école. Préfixez tout ce que vous créez par vos initiales : `xy-hireme-api`, `xy-hireme-spa`.

1. **L'API.** *App registrations* → *New registration* → `xy-hireme-api`, *Single tenant*.
   - *Expose an API* : acceptez l'*Application ID URI*, puis ajoutez les scopes `Missions.Read` et `Missions.Write`.
   - *App roles* : créez `Client`, `Freelancer`, `Admin` (type *Users/Groups*).
   - *Manifest* : `requestedAccessTokenVersion` à `2`.
2. **Le client.** *New registration* → `xy-hireme-spa`.
   - *Authentication* → *Add Redirect URI* → *Single-page application* → `http://localhost:<votre port>/scalar/`.
   - *API permissions* → *Add a permission* → *My APIs* → votre API → cochez les deux scopes.
3. **Votre rôle.** *Enterprise applications* → `xy-hireme-api` → *Users and groups* → *Add user/group* → vous-même, rôle `Client`.
4. **La configuration.** Créez `appsettings.Entra.json` sur le modèle de la démo `A06-secured-api` (`appsettings.Entra.example.json`) avec vos trois ids. Ajoutez ce fichier à `.gitignore`.
5. **Scalar.** Ajoutez les packages `Microsoft.AspNetCore.OpenApi` et `Scalar.AspNetCore`, puis recopiez depuis la démo A06 le bloc `AddOpenApi` et le bloc `MapScalarApiReference`.
6. Lancez avec le profil `entra`, ouvrez `/scalar/`, cliquez sur **Authorize**.

**Vous avez réussi si :** après *Authorize*, `GET /v1/me` montre vos claims `roles` et `scp`, et `POST /v1/missions` répond 201.

**Pour aller plus loin :** enregistrez `xy-hireme-daemon`, donnez-lui une permission d'application, et appelez votre API avec la démo `A07-daemon-client-credentials`.

Aucun code de votre API ne change entre le lab 2 et le lab final : seulement la configuration. C'est le but.
