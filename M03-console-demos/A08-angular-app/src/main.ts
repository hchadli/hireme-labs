import { bootstrapApplication } from '@angular/platform-browser';
import { PublicClientApplication } from '@azure/msal-browser';
import { App } from './app/app';
import { AuthSettings, appConfig } from './app/app.config';

// 1. Read the ids of YOUR app registrations (public/auth.config.json). They are not secrets.
const settings: AuthSettings = await (await fetch('auth.config.json')).json();

// 2. The sign-in library. A browser app is a PUBLIC client: an id, and NO secret.
const msal = new PublicClientApplication({
  auth: {
    clientId: settings.spaClientId,
    authority: `https://login.microsoftonline.com/${settings.tenantId}`,
    redirectUri: 'http://localhost:4200',
  },
  cache: { cacheLocation: 'sessionStorage' },     // the tokens are forgotten when the tab closes
});
await msal.initialize();

// 3. Are we coming BACK from the sign-in page? Then the address holds the code:
//    this line exchanges it for tokens (authorization code + PKCE), before Angular starts.
await msal.handleRedirectPromise();

await bootstrapApplication(App, appConfig(msal, settings));
