
import { HttpErrorResponse, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, share, switchMap, throwError } from 'rxjs';
import { Auth } from './auth';
import { Api, UserDto } from './api';
import { ToastService } from './toast';

/**
 * Ensures several parallel requests failing with 401 share ONE refresh call
 * instead of hammering /auth/refresh with the (now-rotated) same token.
 */
@Injectable({ providedIn: 'root' })
class TokenRefresher {
  private api = inject(Api);
  private pending$: Observable<UserDto> | null = null;

  refresh(refreshToken: string): Observable<UserDto> {
    if (!this.pending$) {
      this.pending$ = this.api.refresh(refreshToken).pipe(share());
      // Reset the shared slot once the refresh call settles.
      this.pending$.subscribe({
        error: () => (this.pending$ = null),
        complete: () => (this.pending$ = null),
      });
    }
    return this.pending$;
  }
}

const REDIRECT_HEADER = 'X-Retry-Auth'; // marks the retry so we never loop

export function appInterceptor(req: HttpRequest<unknown>, next: HttpHandlerFn) {
  const auth = inject(Auth);
  const refresher = inject(TokenRefresher);
  const token = auth.token;
  const wired = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(wired).pipe(
    catchError((err: HttpErrorResponse) => {
      const isAuthEndpoint = req.url.includes('/auth/');
      const alreadyRetried = req.headers.get(REDIRECT_HEADER) === '1';

      // Access token expired → try to mint a fresh pair, then replay the original request once.
      if (err.status === 401 && !isAuthEndpoint && !alreadyRetried && auth.refreshToken) {
        return refresher.refresh(auth.refreshToken).pipe(
          switchMap(user => {
            auth.set(user);
            return next(req.clone({
              setHeaders: { Authorization: `Bearer ${user.token}`, [REDIRECT_HEADER]: '1' },
            }));
          }),
          catchError(refreshErr => {
            auth.logout();
            inject(Router).navigate(['/login']);
            inject(ToastService).error('Session expired — sign in again.');
            return throwError(() => refreshErr);
          })
        );
      }

      if (err.status === 401) {
        auth.logout();
        inject(Router).navigate(['/login']);
        inject(ToastService).error('Session expired — sign in again.');
      } else if (!isAuthEndpoint) {
        const msg = err.error?.error ?? err.message ?? 'Something went wrong.';
        inject(ToastService).error(typeof msg === 'string' ? msg : 'Something went wrong.');
      }
      return throwError(() => err);
    })
  );
}
