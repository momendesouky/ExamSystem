
import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { Auth } from './auth';

export const authGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  return auth.user() ? true : inject(Router).parseUrl('/login');
};

export const homeRedirect: CanActivateFn = (): UrlTree => {
  const auth = inject(Auth);
  return inject(Router).parseUrl(auth.role() === 'Instructor' ? '/teach' : '/board');
};

export const studentGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  if (auth.user() && auth.role() === 'Student') return true;
  return inject(Router).parseUrl(auth.user() ? '/teach' : '/login');
};

export const instructorGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  if (auth.user() && auth.role() === 'Instructor') return true;
  return inject(Router).parseUrl(auth.user() ? '/board' : '/login');
};

export const guestGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  if (!auth.user()) return true;
  return inject(Router).parseUrl(auth.role() === 'Instructor' ? '/teach' : '/board');
};
