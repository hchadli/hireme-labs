import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { MsalService } from '@azure/msal-angular';
import { AccountInfo } from '@azure/msal-browser';
import { AUTH_SETTINGS, apiScopes } from './app.config';

interface Call {
  request: string;
  status: number;
  meaning: string;
  body: string;
}

@Component({
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly msal = inject(MsalService);
  private readonly http = inject(HttpClient);
  private readonly settings = inject(AUTH_SETTINGS);

  // Who is signed in? (null = nobody)
  readonly account = signal<AccountInfo | null>(this.msal.instance.getAllAccounts()[0] ?? null);
  readonly isSignedIn = computed(() => this.account() !== null);
  readonly calls = signal<Call[]>([]);

  signIn(): void {
    // The browser LEAVES for the sign-in page of Entra ID. The password is typed there, never here.
    this.msal.loginRedirect({ scopes: apiScopes(this.settings) });
  }

  signOut(): void {
    this.msal.logoutRedirect();
  }

  // The API answers with the claims it found in the token. We keep the three that decide what we may do.
  whoAmI(): void {
    this.http.get<{ type: string; value: string }[]>(this.settings.apiUrl + '/v1/me').subscribe({
      next: claims => {
        const useful = claims.filter(claim => ['name', 'roles', 'scp'].includes(claim.type));
        this.add('GET /v1/me', 200, useful.map(claim => `${claim.type} = ${claim.value}`).join('   |   '));
      },
      error: (error: HttpErrorResponse) => this.add('GET /v1/me', error.status, JSON.stringify(error.error ?? '')),
    });
  }

  readMissions(): void {
    this.call('GET', '/v1/missions');
  }

  publishMission(): void {
    this.call('POST', '/v1/missions', { title: 'Mobile app', budget: 3000 });
  }

  deleteMission(): void {
    this.call('DELETE', '/v1/missions/1');
  }

  // The same request, sent by hand with NO token: the API answers 401.
  async readWithoutToken(): Promise<void> {
    const response = await fetch(`${this.settings.apiUrl}/v1/missions`);
    this.add('GET /v1/missions (no token)', response.status, await response.text());
  }

  private call(method: string, path: string, body?: unknown): void {
    // No token written here: the interceptor of app.config.ts adds it.
    this.http.request(method, this.settings.apiUrl + path, { body, observe: 'response' }).subscribe({
      next: response => this.add(`${method} ${path}`, response.status, JSON.stringify(response.body ?? '')),
      error: (error: HttpErrorResponse) => this.add(`${method} ${path}`, error.status, JSON.stringify(error.error ?? '')),
    });
  }

  private add(request: string, status: number, body: string): void {
    const meaning =
      status === 401 ? 'Unauthorized: the API does not know who is calling'
      : status === 403 ? 'Forbidden: the API knows you, and the answer is no'
      : status >= 200 && status < 300 ? 'OK'
      : 'error';
    this.calls.update(calls => [{ request, status, meaning, body: body.slice(0, 400) }, ...calls]);
  }
}
