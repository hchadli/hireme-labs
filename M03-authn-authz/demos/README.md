# Démos — M03 « Authentification et autorisation »

Une démo par idée du deck M03. Chaque démo a un code qui ne change jamais, de `A01` à `A09` : c'est le début du nom de son dossier, et c'est l'étiquette « démo A03 » affichée en bas à droite des slides.

## Lancer une démo

```bash
cd M03-authn-authz/demos/A03-roles-scopes-policies
dotnet run
```

Il faut le SDK **.NET 10**. Les démos A01 à A05, et A09, ne demandent ni compte ni réseau : chacune fabrique ses propres tokens, et A02, A03 et A04 démarrent une vraie petite API sur votre PC le temps de l'appeler. Les démos A06, A07 et A08 vont ensemble et utilisent **vos** enregistrements d'applications dans Entra ID ; A08 demande aussi Node.js.

## Les démos

| Code | Dossier | Ce que la démo montre | Commande |
|------|---------|-----------------------|----------|
| A01 | `A01-read-a-token` | Ce qu'il y a dans un token (un JWT), et pourquoi personne ne peut le modifier | `dotnet run` |
| A02 | `A02-unauthorized-or-forbidden` | 401 ou 403 ? Une vraie API, six appelants, et ce que chacun reçoit | `dotnet run` |
| A03 | `A03-roles-scopes-policies` | Rôles, scopes et policies : qui a le droit de quoi sur les missions | `dotnet run` |
| A04 | `A04-ownership` | La propriété : un client ne modifie que ses propres missions | `dotnet run` |
| A05 | `A05-pkce` | Authorization code + PKCE, étape par étape | `dotnet run` |
| A06 | `A06-secured-api` | L'API HireMe sécurisée : tokens locaux ou Entra ID, seule la configuration change | `dotnet run` ou `dotnet run --launch-profile entra` |
| A07 | `A07-daemon-client-credentials` | Un programme sans utilisateur appelle l'API : client credentials | `dotnet run` |
| A08 | `A08-angular-app` | Une très petite app Angular connecte un utilisateur et appelle l'API | `npm install` puis `npm start` |
| A09 | `A09-mutual-tls` | Certificats, autorité (CA) et mTLS : deux API qui se prouvent qui elles sont | `dotnet run` |

## Ce que vous devez voir

### A01-read-a-token

```text
── 1. A token is one line of text, in three parts separated by dots ──
   eyJhbGciOiJIUz...ldUIn0.eyJhdWQiOiJoaX...l0ZSJ9.GgYLacdbgs0zEw...EaqJIY
   (364 characters; shortened here)
   header . payload . signature

── 2. The header and the payload are NOT secret: anyone can read them ──
   header   {"alg":"HS256","kid":"key-1","typ":"JWT"}
   payload:
   ╭───────┬──────────────────────────────┬──────────────────────────────────────────╮
   │ Claim │ Value                        │ What it says                             │
   ├───────┼──────────────────────────────┼──────────────────────────────────────────┤
   │ aud   │ hireme-api                   │ audience: the API it is for              │
   │ iss   │ https://login.hireme.test    │ issuer: who made the token               │
   │ exp   │ 1797242400                   │ expires at: after this, refused          │
   │ iat   │ 1797238800                   │ issued at (seconds since 1970)           │
   │ nbf   │ 1797238800                   │ not valid before                         │
   │ sub   │ clara-42                     │ subject: the id of the user              │
   │ name  │ Clara Dubois                 │ a name to display                        │
   │ roles │ Client                       │ what the user IS                         │
   │ scp   │ Missions.Read Missions.Write │ scopes: what the APP may do for the user │
   ╰───────┴──────────────────────────────┴──────────────────────────────────────────╯
   So: never put a password or a secret in a token.

── 3. The signature: the API checks that nothing was changed ──
   the original token                    : accepted
   the same token, 'Client' -> 'Admin'   : refused   SecurityTokenInvalidSignatureException
   Readable by everyone, changeable by nobody: only the identity provider has the key that signs.
```

### A02-unauthorized-or-forbidden

```text
── The two questions an API asks, in this order ──
   request ──► 1. WHO are you? (authentication) ──► 2. MAY you do this? (authorization) ──► the endpoint
               401 Unauthorized: I cannot tell     403 Forbidden: I know you, and it is no

── Six callers, one API ──
   ╭─────────────────────────────────┬───────────────────────┬──────────────────┬──────────────────────────────────────╮
   │ The caller sends                │ Request               │ Status           │ Header WWW-Authenticate              │
   ├─────────────────────────────────┼───────────────────────┼──────────────────┼──────────────────────────────────────┤
   │ no token                        │ GET /health           │ 200 OK           │                                      │
   │ no token                        │ GET /v1/missions      │ 401 Unauthorized │ Bearer                               │
   │ an expired token                │ GET /v1/missions      │ 401 Unauthorized │ invalid_token: "The token expired"   │
   │ a token made for another API    │ GET /v1/missions      │ 401 Unauthorized │ invalid_token: "The audience         │
   │                                 │                       │                  │ '(null)' is invalid"                 │
   │ a token signed with another key │ GET /v1/missions      │ 401 Unauthorized │ invalid_token: "The signature is     │
   │                                 │                       │                  │ invalid"                             │
   │ a valid token, role Client      │ GET /v1/missions      │ 200 OK           │                                      │
   │ a valid token, role Client      │ DELETE /v1/missions/1 │ 403 Forbidden    │                                      │
   │ a valid token, role Admin       │ DELETE /v1/missions/1 │ 204 NoContent    │                                      │
   ╰─────────────────────────────────┴───────────────────────┴──────────────────┴──────────────────────────────────────╯
   401: come back with a (better) token.   403: a new token will not help, you lack the right.
```

### A03-roles-scopes-policies

```text
── Three words, three questions ──
   ╭────────────────────────┬─────────────────────────────────────┬───────────────┬────────────────────────────────────╮
   │ Word                   │ The question                        │ In the token  │ Example                            │
   ├────────────────────────┼─────────────────────────────────────┼───────────────┼────────────────────────────────────┤
   │ Role                   │ what IS the user?                   │ roles         │ Client, Freelancer, Admin          │
   │ Scope                  │ what may the APP do for the user?   │ scp           │ Missions.Read, Missions.Write      │
   │ Application permission │ what may a program do with NO user? │ roles         │ Missions.Read.All                  │
   │ Policy                 │ the rule of the API, with a name    │ (in the code) │ CanPublishMissions = Client +      │
   │                        │                                     │               │ Missions.Write                     │
   ╰────────────────────────┴─────────────────────────────────────┴───────────────┴────────────────────────────────────╯

── Six callers, five endpoints ──
   ╭────────────────────────┬─────────────┬────────────┬──────────────────┬────────────────────┬───────────────────────╮
   │ Caller                 │ GET /health │ GET /v1/me │ GET /v1/missions │ POST /v1/missions  │ DELETE /v1/missions/1 │
   ├────────────────────────┼─────────────┼────────────┼──────────────────┼────────────────────┼───────────────────────┤
   │ the rule               │ open        │ signed in  │ CanReadMissions  │ CanPublishMissions │ AdminOnly             │
   │ nobody (no token)      │ 200         │ 401        │ 401              │ 401                │ 401                   │
   │ Clara, Client, app     │ 200         │ 200        │ 200              │ 201                │ 403                   │
   │ with Read + Write      │             │            │                  │                    │                       │
   │ Clara, Client, app     │ 200         │ 200        │ 200              │ 403                │ 403                   │
   │ with Read only         │             │            │                  │                    │                       │
   │ Lucas, Freelancer, app │ 200         │ 200        │ 200              │ 403                │ 403                   │
   │ with Read + Write      │             │            │                  │                    │                       │
   │ Sofia, Admin, app with │ 200         │ 200        │ 200              │ 403                │ 204                   │
   │ Read + Write           │             │            │                  │                    │                       │
   │ the nightly job, no    │ 200         │ 200        │ 200              │ 403                │ 403                   │
   │ user,                  │             │            │                  │                    │                       │
   │ Missions.Read.All      │             │            │                  │                    │                       │
   ╰────────────────────────┴─────────────┴────────────┴──────────────────┴────────────────────┴───────────────────────╯
   Line 3: Clara IS a client, but this app may only read: 403. The role and the scope are both needed.
   Line 4: the app may write, but Lucas is not a client: 403.
   Last line: no user at all. The job gets what its own permission allows, nothing more.
```

### A04-ownership

```text
── What a role can say, and what it cannot ──
   the role says : "Clara is a Client"                       ──► checked by a policy, before the endpoint
   the rule says : "a client changes only THEIR OWN missions"   ──► needs the mission: checked in the handler
   ╭─────────┬─────────────────┬────────────────────────────────────────────────╮
   │ Mission │ Title           │ Owner (the 'sub' of the token that created it) │
   ├─────────┼─────────────────┼────────────────────────────────────────────────┤
   │ 1       │ Booking website │ clara                                          │
   │ 2       │ Logo redesign   │ karim                                          │
   ╰─────────┴─────────────────┴────────────────────────────────────────────────╯

── Who may change the budget of a mission? ──
   ╭───────────────────┬────────────────────────────┬───────────────┬────────────────────────────────────────────╮
   │ Caller            │ Request                    │ Status        │ Why                                        │
   ├───────────────────┼────────────────────────────┼───────────────┼────────────────────────────────────────────┤
   │ clara, Client     │ PUT /v1/missions/1/budget  │ 204 NoContent │ the mission is hers                        │
   │ karim, Client     │ PUT /v1/missions/1/budget  │ 403 Forbidden │ he IS a client, but the mission is Clara's │
   │ sofia, Admin      │ PUT /v1/missions/1/budget  │ 204 NoContent │ an admin may change any mission            │
   │ lucas, Freelancer │ PUT /v1/missions/1/budget  │ 403 Forbidden │ stopped by the role, before the handler    │
   │ clara, Client     │ PUT /v1/missions/99/budget │ 404 NotFound  │ there is no mission 99                     │
   ╰───────────────────┴────────────────────────────┴───────────────┴────────────────────────────────────────────╯
   The id of the caller comes from the TOKEN, never from the request: a body can lie, a signed token cannot.
```

### A05-pkce

```text
── The actors ──
   the app (Angular, in the browser)      the identity provider (Entra ID)      the API (HireMe)
   The app never sees the password: the user types it on the provider's page.

── Step 1. The app invents a secret for THIS sign-in: the code verifier ──
   code_verifier  = dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk   kept in the app, never sent yet

── Step 2. It sends only the FINGERPRINT of that secret: the code challenge ──
   code_challenge = E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM   = SHA-256 of the verifier: one way only

── Step 3. The browser goes to the provider's sign-in page ──
   app ──browser redirect──► provider
   GET https://login.hireme.test/authorize
         ?response_type=code
         &client_id=hireme-spa
         &redirect_uri=http://localhost:4200
         &scope=Missions.Read Missions.Write
         &code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM
         &code_challenge_method=S256

── Step 4. The user signs in THERE; the provider sends the browser back with a code ──
   provider ──browser redirect──► app
   http://localhost:4200/?code=SplxlOBeZQQYbYS6WxSbIA   valid once, for a minute: NOT a token yet

── Step 5. The app exchanges the code, and now reveals the verifier ──
   app ──POST /token: code + code_verifier──► provider
   the provider computes SHA-256 of the verifier and compares it with the challenge of step 3
   same fingerprint: here is the access token   eyJhbGciOi...(a JWT, like in demo A01)

── Step 6. The app calls the API with the token ──
   app ──GET /v1/missions, header 'Authorization: Bearer <token>'──► API

── Why PKCE: a thief who catches the code cannot use it ──
   the thief reads the code in the URL: Qcb0Orv1zh30vL1MPRsbm-diHiMwcLyZvn1arpZv-Jxf_11jnpEX3Tgfvk
   thief ──POST /token: code + a guessed verifier──► provider: refused, the fingerprint does not match
   The code alone is worthless. That is what PKCE adds (say "pixy": Proof Key for Code Exchange).
```

### A06-secured-api

Le même code d'API fait confiance à deux émetteurs de tokens. Seule la configuration change.

**Avec des tokens locaux (aucun compte)**

```bash
dotnet user-jwts create --name clara --audience hireme-api --claim "roles=Client" --claim "scp=Missions.Read Missions.Write"
dotnet run
```

Ouvrez http://localhost:5080/scalar/, choisissez le type d'authentification « Bearer », collez le token, et appelez les endpoints.

**Avec Entra ID**

1. Copiez `appsettings.Entra.example.json` vers `appsettings.Entra.json` et remplacez les trois identifiants par les vôtres.
2. `dotnet run --launch-profile entra`
3. Ouvrez http://localhost:5080/scalar/ et cliquez sur **Authorize** : Scalar vous connecte (authorization code + PKCE).

Au démarrage, l'API affiche à qui elle fait confiance et la règle de chaque endpoint :

```text
── HireMe API: who do I trust? ──
   tokens made by  : dotnet-user-jwts
   tokens made for : hireme-api
   sign-in page    : none: paste a token made by 'dotnet user-jwts create'
```

### A07-daemon-client-credentials

Un programme sans utilisateur (une tâche de nuit). Il prouve qui il est avec son propre identifiant et son secret.
Le secret est rangé avec `dotnet user-secrets`, jamais dans un fichier du repository : les quatre commandes sont en haut de `Program.cs`.
Démarrez d'abord A06 avec le profil `entra`, puis `dotnet run` ici.

```text
── 3. Call the API with the token ──
   GET    /v1/missions       200 OK   reading: allowed by Missions.Read.All
   DELETE /v1/missions/1     403 Forbidden   deleting: this program has no such right
```

### A08-angular-app

Angular 20 avec MSAL Angular. Lisez son propre `README.md` : trois étapes, et un tableau des fichiers à ouvrir.

### A09-mutual-tls

La démo crée sa propre autorité (CA) en mémoire : rien n'est installé sur votre PC. Les certificats changent à chaque lancement.

```text
── 1. The authority (CA) creates itself ──
   certificate   for: HireMe CA   signed by: HireMe CA   it signed itself: this is a ROOT certificate

── 2. API A asks for a certificate ──
   API A makes two keys: a public one and a private one
   API A ──request: my name + my public key──► CA      the private key stays in API A
   API A ◄──the same thing, signed: a certificate── CA
   certificate   for: api-a   signed by: HireMe CA   contains a private key? no

── 3. API B gets one too, in the same way ──
   certificate   for: api-b   signed by: HireMe CA   the one it shows to its callers

── 4. Who holds what ──
╭───────┬─────────────────────┬─────────────────────┬──────────────────────────────────╮
│       │ Its own certificate │ Its own private key │ To check the other one           │
├───────┼─────────────────────┼─────────────────────┼──────────────────────────────────┤
│ API A │ api-a               │ yes, secret         │ the public certificate of the CA │
│ API B │ api-b               │ yes, secret         │ the public certificate of the CA │
╰───────┴─────────────────────┴─────────────────────┴──────────────────────────────────╯
   API B has never received the certificate of API A. It will see it during the call.

── 5. API A calls API B ──
   API A ──hello──► API B
   API A ◄──my certificate: api-b── API B      A checks: signed by our CA?  This half is ordinary HTTPS.
   API A ──my certificate: api-a──► API B      B checks: signed by our CA?  This half makes it MUTUAL.
   API A ──GET /payments──► API B             200 OK

── 6. Five callers, one API B ──
╭───────────────────────────────────────┬─────────────────┬─────────────────────────────────────────────╮
│ The caller shows                      │ Answer of API B │ Why                                         │
├───────────────────────────────────────┼─────────────────┼─────────────────────────────────────────────┤
│ the certificate of api-a              │ 200 OK          │ signed by our CA, and api-a is allowed      │
│ nothing                               │ no connection   │ API B requires a certificate                │
│ a forged 'api-a', signed by a fake CA │ no connection   │ right name, wrong signature                 │
│ the public part of api-a, copied      │ no connection   │ without the private key, it proves nothing  │
│ the certificate of api-c              │ 403 Forbidden   │ we know who it is, but it has no right here │
╰───────────────────────────────────────┴─────────────────┴─────────────────────────────────────────────╯

── 7. The other direction: a false API B ──
   API A ──hello──► false API B             no connection
   API A refuses to go on: the certificate of this server is not signed by our CA.

── 8. The other way: API B received the public certificate of API A in advance ──
   API A shows that certificate                  200 OK
   next month, API A shows its new certificate   no connection
   It works without a CA, but every renewal must be sent to API B again.

── 9. Two companies, two authorities ──
   API A has a certificate signed by Partner CA. API B has one signed by HireMe CA.
   API B trusts only HireMe CA                   no connection
   API B was given the Partner CA beforehand     200 OK
   Each side must already trust the authority of the OTHER side.
```
