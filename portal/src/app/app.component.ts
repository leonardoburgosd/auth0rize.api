import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';

import { PortalSession } from './auth/models';
import { AuthPageType, AuthPageVariant, completePortalLogin, messageOf, routeFromPath } from './auth/portal';
import { readSession, saveSession, setFlash } from './auth/storage';
import { AuthPageComponent } from './pages/auth-page.component';
import { SessionPageComponent } from './pages/session-page.component';

/**
 * El portal es la pantalla de autenticación del SSO: la aplicación integrada
 * llega aquí con su configuración en la URL y, al terminar, se le devuelve el
 * authorization code. También conserva una sesión propia (client_id del portal)
 * para poder configurar el segundo factor.
 */
@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AuthPageComponent, SessionPageComponent],
  template: `
    @if (mode() === 'page') {
      <app-auth-page [page]="page()" [variant]="variant()" />
    } @else if (mode() === 'session' && session(); as current) {
      <app-session-page [session]="current" />
    } @else {
      <div class="flex min-h-screen items-center justify-center bg-slate-50">
        <span class="h-9 w-9 animate-spin rounded-full border-2 border-slate-300 border-t-indigo-600"></span>
      </div>
    }
  `
})
export class AppComponent implements OnInit {
  readonly mode = signal<'boot' | 'page' | 'session'>('boot');
  readonly page = signal<AuthPageType>('LOGIN');
  readonly variant = signal<AuthPageVariant>('default');
  readonly session = signal<PortalSession | null>(null);

  async ngOnInit(): Promise<void> {
    const params = new URLSearchParams(window.location.search);
    const code = params.get('code');
    const error = params.get('error');

    if (code) {
      try {
        const session = await completePortalLogin(code, params.get('state'));
        saveSession(session);
        this.session.set(session);
        this.mode.set('session');
        window.history.replaceState({}, document.title, '/');
      } catch (e) {
        setFlash(messageOf(e));
        window.location.assign('/login');
      }
      return;
    }

    if (error) {
      setFlash(params.get('error_description') || `El proveedor devolvió el error «${error}».`);
      window.history.replaceState({}, document.title, '/');
      window.location.assign('/login');
      return;
    }

    const route = routeFromPath(window.location.pathname, window.location.search);
    if (!route) {
      this.page.set('LOGIN');
      this.mode.set('page');
      return;
    }

    const path = window.location.pathname.replace(/\/+$/, '') || '/';
    const session = path === '/' ? readSession() : null;
    if (session) {
      this.session.set(session);
      this.mode.set('session');
      return;
    }

    this.page.set(route.page);
    this.variant.set(route.variant);
    this.mode.set('page');
  }
}
