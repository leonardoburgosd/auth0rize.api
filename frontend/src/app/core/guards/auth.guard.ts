import { inject } from '@angular/core';
import { Router, CanActivateFn } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { SetupService } from '../services/setup.service';

export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isLoggedIn() && authService.isPanelUser()) {
    return true;
  }

  if (authService.isLoggedIn() && !authService.isPanelUser()) {
    authService.discardSession();
    return router.createUrlTree(['/login'], { queryParams: { reason: 'no-panel' } });
  }

  // Token presente pero expirado/inválido: mostrar reautenticación en vez de login genérico.
  if (authService.getToken() || authService.getLastKnownUser()) {
    const lastUser = authService.expireSession();
    return router.createUrlTree(['/login'], {
      queryParams: { reason: 'session-expired', user: lastUser || null }
    });
  }

  return router.createUrlTree(['/login']);
};

export const loginGuard: CanActivateFn = () => {
  const setupService = inject(SetupService);
  const router = inject(Router);

  return setupService.getStatus().pipe(
    map(res => {
      const s = res.data;
      // En modo demo las cuentas ya las crea el seeder del backend, así que la
      // configuración inicial (que exige configurar el correo) no aplica.
      if (s?.isDemo) return true;
      if (s && !s.hasActiveSuperadmin && !s.hasPendingSuperadmin) {
        return router.createUrlTree(['/setup']);
      }
      return true;
    }),
    catchError(() => of(true))
  );
};

export const setupGuard: CanActivateFn = () => {
  const setupService = inject(SetupService);
  const router = inject(Router);

  // En modo demo no se muestra el asistente de configuración inicial: las
  // cuentas de demostración existen desde el arranque y el correo no se puede
  // configurar (la API responde 403 en modo demo).
  return setupService.getStatus().pipe(
    map(res => (res.data?.isDemo ? router.createUrlTree(['/login']) : true)),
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

export const emailSettingsGuard: CanActivateFn = () => {
  const setupService = inject(SetupService);
  const authService = inject(AuthService);
  const router = inject(Router);

  return setupService.getStatus().pipe(
    map(res => {
      const s = res.data;
      if (s && !s.isInitialized) {
        return true;
      }
      return authService.isLoggedIn() ? true : router.createUrlTree(['/login']);
    }),
    catchError(() => of(authService.isLoggedIn() ? true : router.createUrlTree(['/login'])))
  );
};
