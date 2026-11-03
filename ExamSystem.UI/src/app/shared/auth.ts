
import { Injectable, signal, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Api, UserDto } from './api';

export interface Session {
  id: string; displayName: string; email: string; roles: string[];
  token: string; refreshToken: string; refreshTokenExpiresOn: string;
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private api = inject(Api);
  readonly user = signal<Session | null>(this.restore());
  readonly role = computed(() => this.user()?.roles[0] ?? null);

  private restore(): Session | null {
    try { return JSON.parse(localStorage.getItem('exam-session') || 'null'); } catch { return null; }
  }

  get token(): string | null { return this.user()?.token ?? null; }
  get refreshToken(): string | null { return this.user()?.refreshToken ?? null; }

  /** Token sealed in storage is only ever the short-lived access token. */
  set(user: UserDto) {
    const s: Session = {
      id: user.id, displayName: user.displayName, email: user.email, roles: user.roles,
      token: user.token, refreshToken: user.refreshToken, refreshTokenExpiresOn: user.refreshTokenExpiresOn
    };
    localStorage.setItem('exam-session', JSON.stringify(s));
    this.user.set(s);
  }

  /** Clears the local session only (no server call). */
  logout() { localStorage.removeItem('exam-session'); this.user.set(null); }

  /** Revokes the refresh token server-side, then clears the local session. */
  async serverLogout(): Promise<void> {
    const rt = this.refreshToken;
    try {
      if (rt) await firstValueFrom(this.api.logout(rt));
    } catch { /* best-effort: the local session is cleared regardless */ }
    finally { this.logout(); }
  }

  initials(): string {
    const parts = (this.user()?.displayName ?? '').split(' ').filter(Boolean);
    return ((parts[0]?.[0] ?? '?') + (parts[1]?.[0] ?? '')).toUpperCase();
  }
}
