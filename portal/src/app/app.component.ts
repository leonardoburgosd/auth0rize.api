import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';

import { OAuthService } from './auth/oauth.service';
import { PortalSession } from './auth/models';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="shell">
      @if (loading()) {
        <section class="card">
          <span class="spinner" aria-hidden="true"></span>
          <h1>Validando la respuesta del proveedor…</h1>
          <p class="muted">Estamos cerrando tu inicio de sesión.</p>
        </section>
      } @else if (session(); as current) {
        <section class="card">
          <p class="eyebrow">Sesión activa</p>
          <h1>Hola, {{ displayName(current) }}</h1>
          <p class="muted">{{ current.user.email }}</p>

          <dl class="details">
            <div>
              <dt>Usuario</dt>
              <dd>{{ current.user.userName || '—' }}</dd>
            </div>
            <div>
              <dt>Identificador</dt>
              <dd>{{ current.user.sub }}</dd>
            </div>
            <div>
              <dt>Email verificado</dt>
              <dd>{{ current.user.emailVerified ? 'Sí' : 'No' }}</dd>
            </div>
          </dl>

          <button type="button" class="secondary" (click)="logout()">Cerrar sesión</button>
        </section>
      } @else {
        <section class="card">
          <p class="eyebrow">Auth0rize SSO</p>
          <h1>Portal Clientes</h1>
          <p class="muted">Inicia sesión con tu cuenta para acceder a la aplicación.</p>

          @if (error()) {
            <p class="alert" role="alert">{{ error() }}</p>
          }
          @if (notice()) {
            <p class="notice">{{ notice() }}</p>
          }

          <button type="button" (click)="login()">Iniciar sesión</button>
          <p class="hint">Te redirigiremos al proveedor de identidad para autenticarte.</p>
        </section>
      }
    </main>
  `,
  styles: [
    `
      :host {
        display: block;
        min-height: 100vh;
      }

      .shell {
        display: flex;
        min-height: 100vh;
        align-items: center;
        justify-content: center;
        padding: 24px;
      }

      .card {
        width: 100%;
        max-width: 420px;
        padding: 36px 32px;
        border-radius: 16px;
        background: #ffffff;
        box-shadow: 0 24px 60px rgba(79, 70, 229, 0.14);
        text-align: center;
      }

      .eyebrow {
        margin: 0 0 8px;
        font-size: 11px;
        font-weight: 700;
        letter-spacing: 0.14em;
        text-transform: uppercase;
        color: #7c3aed;
      }

      h1 {
        margin: 0 0 8px;
        font-size: 22px;
        line-height: 1.25;
        color: #0f172a;
      }

      .muted {
        margin: 0 0 20px;
        font-size: 14px;
        color: #64748b;
      }

      button {
        width: 100%;
        padding: 12px 18px;
        border: 0;
        border-radius: 10px;
        background: #4f46e5;
        color: #ffffff;
        font-size: 14px;
        font-weight: 600;
        transition: background 0.15s ease;
      }

      button:hover {
        background: #4338ca;
      }

      button.secondary {
        margin-top: 24px;
        background: #f1f5f9;
        color: #334155;
      }

      button.secondary:hover {
        background: #e2e8f0;
      }

      .alert {
        margin: 0 0 16px;
        padding: 10px 12px;
        border-radius: 8px;
        border: 1px solid #fecaca;
        background: #fef2f2;
        color: #b91c1c;
        font-size: 13px;
        text-align: left;
      }

      .notice {
        margin: 0 0 16px;
        padding: 10px 12px;
        border-radius: 8px;
        border: 1px solid #bbf7d0;
        background: #f0fdf4;
        color: #15803d;
        font-size: 13px;
      }

      .hint {
        margin: 14px 0 0;
        font-size: 12px;
        color: #94a3b8;
      }

      .details {
        margin: 0;
        padding: 0;
        display: grid;
        gap: 10px;
        text-align: left;
      }

      .details div {
        display: flex;
        justify-content: space-between;
        gap: 12px;
        padding: 8px 12px;
        border-radius: 8px;
        background: #f8fafc;
      }

      dt {
        font-size: 12px;
        color: #64748b;
      }

      dd {
        margin: 0;
        font-size: 13px;
        font-weight: 600;
        color: #0f172a;
        word-break: break-all;
      }

      .spinner {
        display: inline-block;
        width: 28px;
        height: 28px;
        margin-bottom: 16px;
        border: 3px solid #e0e7ff;
        border-top-color: #4f46e5;
        border-radius: 50%;
        animation: spin 0.8s linear infinite;
      }

      @keyframes spin {
        to {
          transform: rotate(360deg);
        }
      }
    `
  ]
})
export class AppComponent implements OnInit {
  private readonly oauth = new OAuthService();

  readonly session = signal<PortalSession | null>(this.oauth.readSession());
  readonly loading = signal(false);
  readonly error = signal('');
  readonly notice = signal('');

  async ngOnInit(): Promise<void> {
    const params = new URLSearchParams(window.location.search);
    const error = params.get('error');
    const description = params.get('error_description');
    const code = params.get('code');

    if (error) {
      this.error.set(description || `El proveedor devolvió el error «${error}».`);
      this.clearQueryString();
      return;
    }

    if (!code) return;

    this.loading.set(true);
    try {
      this.session.set(await this.oauth.completeLogin(code, params.get('state')));
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : 'No se pudo completar el inicio de sesión.');
    } finally {
      this.loading.set(false);
      this.clearQueryString();
    }
  }

  displayName(session: PortalSession): string {
    const full = [session.user.firstName, session.user.lastName].filter(Boolean).join(' ').trim();
    return full || session.user.userName || session.user.email || 'usuario';
  }

  login(): void {
    this.error.set('');
    this.notice.set('');
    void this.oauth.beginLogin();
  }

  logout(): void {
    const current = this.session();
    this.session.set(null);
    this.oauth.clearSession();
    this.notice.set('Cerraste la sesión. Puedes volver a iniciar sesión cuando quieras.');
    if (current) void this.oauth.revoke(current);
  }

  private clearQueryString(): void {
    window.history.replaceState({}, document.title, window.location.pathname);
  }
}
