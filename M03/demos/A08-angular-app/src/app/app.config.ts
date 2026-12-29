import { ApplicationConfig, InjectionToken, provideBrowserGlobalErrorListeners, provideZonelessChangeDetection } from '@angular/core';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { MSAL_INSTANCE, MSAL_INTERCEPTOR_CONFIG, MsalInterceptor, MsalBroadcastService, MsalInterceptorConfiguration, MsalService } from '@azure/msal-angular';
import { InteractionType, IPublicClientApplication } from '@azure/msal-browser';

export interface AuthSettings {
  tenantId: string;
  spaClientId: string;
  apiClientId: string;
  apiUrl: string;
}

export const AUTH_SETTINGS = new InjectionToken<AuthSettings>('AUTH_SETTINGS');

// The scopes this app asks for: "let me read and write missions FOR the signed-in user".
export function apiScopes(settings: AuthSettings): string[] {
  return [`api://${settings.apiClientId}/Missions.Read`, `api://${settings.apiClientId}/Missions.Write`];
}

export function appConfig(msal: IPublicClientApplication, settings: AuthSettings): ApplicationConfig {
  // "Every request to the API gets a token with these scopes." Nothing else gets a token.
  const interceptorConfig: MsalInterceptorConfiguration = {
    interactionType: InteractionType.Redirect,
    protectedResourceMap: new Map([[`${settings.apiUrl}/v1/*`, apiScopes(settings)]]),
  };

  return {
    providers: [
      provideBrowserGlobalErrorListeners(),
      provideZonelessChangeDetection(),
      { provide: AUTH_SETTINGS, useValue: settings },
      { provide: MSAL_INSTANCE, useValue: msal },
      { provide: MSAL_INTERCEPTOR_CONFIG, useValue: interceptorConfig },
      MsalService,
      MsalBroadcastService,          // needed by the interceptor: without it, no token is added and nothing warns you
      provideHttpClient(withInterceptorsFromDi()),
      { provide: HTTP_INTERCEPTORS, useClass: MsalInterceptor, multi: true },   // adds "Authorization: Bearer ..."
    ],
  };
}
