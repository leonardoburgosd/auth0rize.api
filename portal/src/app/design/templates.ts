import { AuthPageType } from '../auth/portal';
import { SsoDesign } from './design.service';

const INPUT =
  'w-full rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200';
const LABEL = 'mb-1 block text-sm font-medium text-slate-700';
const BUTTON =
  'w-full rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:opacity-60';
const LINK = 'text-indigo-600 hover:underline';

function card(title: string, subtitle: string, body: string, footer = ''): string {
  return `<div class="flex min-h-screen w-full items-center justify-center bg-gradient-to-br from-slate-100 via-white to-indigo-50 px-4 py-10">
  <div class="w-full max-w-md rounded-2xl bg-white p-8 shadow-xl ring-1 ring-slate-200">
    <div class="mb-6 text-center">
      <img data-sso-logo src="{{logoUrl}}" alt="{{applicationName}}" class="mx-auto mb-4 h-14 w-14 rounded-xl object-contain" />
      <h1 class="text-2xl font-semibold text-slate-900">${title}</h1>
      <p class="mt-1 text-sm text-slate-500">${subtitle}</p>
    </div>
    ${body}
    ${footer}
  </div>
</div>`;
}

const LOGIN = card(
  'Inicia sesión',
  'Accede con tu cuenta de {{domainName}}.',
  `<form class="space-y-4 text-left" novalidate>
  <div>
    <label class="${LABEL}" for="sso-username">Usuario o correo</label>
    <input id="sso-username" name="username" type="text" autocomplete="username" placeholder="tu@correo.com" class="${INPUT}" />
  </div>
  <div>
    <label class="${LABEL}" for="sso-password">Contraseña</label>
    <input id="sso-password" name="password" type="password" autocomplete="current-password" placeholder="••••••••" class="${INPUT}" />
  </div>
  <button type="submit" class="${BUTTON}">Continuar</button>
</form>`,
  `<div class="mt-5 text-center text-sm">
  <a class="${LINK}" href="/forgot-password">¿Olvidaste tu contraseña?</a>
</div>`
);

const FORGOT_PASSWORD = card(
  'Recuperar contraseña',
  'Te enviaremos un enlace para restablecerla.',
  `<form class="space-y-4 text-left" novalidate>
  <div>
    <label class="${LABEL}" for="sso-email">Correo electrónico</label>
    <input id="sso-email" name="email" type="email" autocomplete="email" placeholder="tu@correo.com" class="${INPUT}" />
  </div>
  <button type="submit" class="${BUTTON}">Enviar instrucciones</button>
</form>`,
  `<div class="mt-5 text-center text-sm">
  <a class="${LINK}" href="/login">Volver al inicio de sesión</a>
</div>`
);

const RESET_PASSWORD = card(
  'Nueva contraseña',
  'Define la contraseña con la que accederás.',
  `<form class="space-y-4 text-left" novalidate>
  <div>
    <label class="${LABEL}" for="sso-new-password">Nueva contraseña</label>
    <input id="sso-new-password" name="password" type="password" autocomplete="new-password" placeholder="Mínimo 8 caracteres" class="${INPUT}" />
  </div>
  <div>
    <label class="${LABEL}" for="sso-confirm-password">Confirmar contraseña</label>
    <input id="sso-confirm-password" name="confirmPassword" type="password" autocomplete="new-password" placeholder="Repite la contraseña" class="${INPUT}" />
  </div>
  <button type="submit" class="${BUTTON}">Guardar contraseña</button>
</form>`,
  `<div class="mt-5 text-center text-sm">
  <a class="${LINK}" href="/login">Ir al inicio de sesión</a>
</div>`
);

const MFA = card(
  'Verificación en dos pasos',
  'Ingresa el código de tu aplicación autenticadora.',
  `<form class="space-y-4 text-left" novalidate>
  <div>
    <label class="${LABEL}" for="sso-code">Código de verificación</label>
    <input id="sso-code" name="code" type="text" inputmode="numeric" maxlength="6" autocomplete="one-time-code" placeholder="000000" class="w-full rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-center text-lg tracking-[0.4em] text-slate-900 outline-none transition focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200" />
  </div>
  <button type="submit" class="${BUTTON}">Verificar</button>
</form>`,
  `<div class="mt-5 text-center text-sm">
  <a class="${LINK}" href="/login">Volver al inicio de sesión</a>
</div>`
);

const ACCOUNT_CONFIRMATION = card(
  'Confirmar cuenta',
  'Confirma tu correo para activar el acceso.',
  `<form class="space-y-4" novalidate>
  <button type="submit" class="${BUTTON}">Confirmar mi cuenta</button>
</form>`,
  `<div class="mt-5 text-center text-sm">
  <a class="${LINK}" href="/login">Ir al inicio de sesión</a>
</div>`
);

const TEMPLATES: Record<AuthPageType, string> = {
  LOGIN,
  FORGOT_PASSWORD,
  RESET_PASSWORD,
  MFA,
  ACCOUNT_CONFIRMATION
};

/** Diseño integrado del portal, usado cuando el dominio no tiene plantilla. */
export function defaultTemplate(page: AuthPageType): string {
  return TEMPLATES[page] ?? LOGIN;
}

/** Sustituye los marcadores de marca que admite el editor de plantillas. */
export function applyBranding(html: string, design: SsoDesign): string {
  const name = design.domainName || design.applicationName || 'Auth0rize';

  return html
    .replaceAll('{{logoUrl}}', design.logoUrl ?? '')
    .replaceAll('{{domainName}}', name)
    .replaceAll('{{applicationName}}', design.applicationName || name);
}
