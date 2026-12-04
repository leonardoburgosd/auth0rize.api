import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { environment } from '../../environments/environment';
import { api } from '../auth/api';
import { PortalSession } from '../auth/models';
import { clearSession } from '../auth/storage';

@Component({
  selector: 'app-session-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex min-h-screen items-center justify-center bg-gradient-to-br from-slate-100 via-white to-indigo-50 px-4 py-10">
      <section class="w-full max-w-md rounded-2xl bg-white p-8 text-center shadow-xl ring-1 ring-slate-200">
        <p class="text-xs font-semibold uppercase tracking-[0.14em] text-indigo-600">Sesión activa</p>
        <h1 class="mt-2 text-2xl font-semibold text-slate-900">Hola, {{ displayName() }}</h1>
        <p class="mt-1 text-sm text-slate-500">{{ session().user.email }}</p>

        <dl class="mt-6 grid gap-2 text-left">
          @for (item of details(); track item.label) {
            <div class="flex justify-between gap-3 rounded-lg bg-slate-50 px-3 py-2">
              <dt class="text-xs text-slate-500">{{ item.label }}</dt>
              <dd class="text-sm font-semibold break-all text-slate-900">{{ item.value }}</dd>
            </div>
          }
        </dl>

        <a
          href="/mfa/setup"
          class="mt-6 block rounded-lg border border-slate-300 px-4 py-2.5 text-sm font-semibold text-slate-700 transition hover:bg-slate-100"
        >
          Configurar verificación en dos pasos
        </a>
        <button
          type="button"
          class="mt-2 w-full rounded-lg bg-slate-900 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-slate-800"
          (click)="logout()"
        >
          Cerrar sesión
        </button>
      </section>
    </div>
  `
})
export class SessionPageComponent {
  readonly session = input.required<PortalSession>();

  readonly displayName = computed(() => {
    const user = this.session().user;
    const full = [user.firstName, user.lastName].filter(Boolean).join(' ').trim();
    return full || user.userName || user.email || 'usuario';
  });

  readonly details = computed(() => [
    { label: 'Usuario', value: this.session().user.userName || '—' },
    { label: 'Identificador', value: String(this.session().user.sub) },
    { label: 'Email verificado', value: this.session().user.emailVerified ? 'Sí' : 'No' }
  ]);

  logout(): void {
    const session = this.session();
    clearSession();
    void api.revoke(session.accessToken, session.refreshToken, environment.clientId);
    window.location.assign('/login');
  }
}
