# A08 - A very small Angular app that signs a user in and calls the HireMe API

Angular 20, standalone, with MSAL Angular (authorization code + PKCE).

1. Copy `public/auth.config.example.json` to `public/auth.config.json` and put YOUR ids in it.
2. Start the API: in `../A06-secured-api`, run `dotnet run --launch-profile entra`.
3. Here: `npm install`, then `npm start`, and open http://localhost:4200.

Where to look:

| File | What it shows |
|------|---------------|
| `src/main.ts` | the sign-in library is created; the return from the sign-in page is handled before Angular starts |
| `src/app/app.config.ts` | which requests get a token, and with which scopes |
| `src/app/app.ts` | sign in, sign out, and five calls to the API |
