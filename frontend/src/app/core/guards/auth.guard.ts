import { inject } from '@angular/core';
import { Router, CanActivateFn } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { SetupService } from '../services/setup.service';

export const authGuard: CanActivateFn = (_route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isLoggedIn() && authService.isPanelUser()) {
    return true;
  }

  // Conservar los parámetros OAuth presentes en la URL (si los hay).
  const queryIndex = state.url.indexOf('?');
  const oauthParams: Record<string, string> = {};
  if (queryIndex >= 0) {
    const sp = new URLSearchParams(state.url.slice(queryIndex + 1));
    for (const key of ['client_id', 'redirect_uri', 'scope', 'state', 'code_challenge', 'code_challenge_method']) {
      const value = sp.get(key);
      if (value) oauthParams[key] = value;
    }
  }

  if (authService.isLoggedIn() && !authService.isPanelUser()) {
    authService.discardSession();
    return router.createUrlTree(['/login'], { queryParams: { reason: 'no-panel', ...oauthParams } });
  }

  // Token presente pero expirado/inválido: mostrar reautenticación en vez de login genérico.
  if (authService.getToken() || authService.getLastKnownUser()) {
    const lastUser = authService.expireSession();
    return router.createUrlTree(['/login'], {
      queryParams: { reason: 'session-expired', user: lastUser || null, ...oauthParams }
    });
  }

  return router.createUrlTree(['/login'], { queryParams: oauthParams });
};

export const loginGuard: CanActivateFn = (_route, state) => {
  const setupService = inject(SetupService);
  const router = inject(Router);

  return setupService.getStatus().pipe(
    map(res => {
      const s = res.data;
      if (s && !s.hasActiveSuperadmin && !s.hasPendingSuperadmin) {
        // Conservar los parámetros OAuth (client_id, redirect_uri, ...) al
        // redirigir a /setup para no perder el contexto de la app origen.
        const queryIndex = state.url.indexOf('?');
        const queryParams: Record<string, string> = {};
        if (queryIndex >= 0) {
          const sp = new URLSearchParams(state.url.slice(queryIndex + 1));
          for (const key of ['client_id', 'redirect_uri', 'scope', 'state', 'code_challenge', 'code_challenge_method']) {
            const value = sp.get(key);
            if (value) queryParams[key] = value;
          }
        }
        return router.createUrlTree(['/setup'], { queryParams });
      }
      return true;
    }),
    catchError(() => of(true))
  );
};

export const noAuthGuard: CanActivateFn = (_route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isLoggedIn()) {
    return true;
  }

  const queryIndex = state.url.indexOf('?');
  if (queryIndex >= 0) {
    const params = new URLSearchParams(state.url.slice(queryIndex + 1));
    if (params.get('client_id') && params.get('redirect_uri')) {
      return true;
    }
  }

  return router.createUrlTree(['/dashboard']);
};

export const emailSettingsGuard: CanActivateFn = (_route, state) => {
  const setupService = inject(SetupService);
  const authService = inject(AuthService);
  const router = inject(Router);

  const queryIndex = state.url.indexOf('?');
  const oauthParams: Record<string, string> = {};
  if (queryIndex >= 0) {
    const sp = new URLSearchParams(state.url.slice(queryIndex + 1));
    for (const key of ['client_id', 'redirect_uri', 'scope', 'state', 'code_challenge', 'code_challenge_method']) {
      const value = sp.get(key);
      if (value) oauthParams[key] = value;
    }
  }

  return setupService.getStatus().pipe(
    map(res => {
      const s = res.data;
      if (s && !s.isInitialized) {
        return true;
      }
      return authService.isLoggedIn() ? true : router.createUrlTree(['/login'], { queryParams: oauthParams });
    }),
    catchError(() => of(authService.isLoggedIn() ? true : router.createUrlTree(['/login'], { queryParams: oauthParams })))
  );
};
