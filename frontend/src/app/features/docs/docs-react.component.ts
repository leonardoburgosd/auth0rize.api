import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-react',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO en React</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        SPA pura: flujo Authorization Code + PKCE <strong>sin Client Secret</strong> (la app es
        pública; el secret solo lo usan apps con backend).
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Datos necesarios
      </h2>
      <ul class="mt-3 list-disc space-y-1 pl-5 text-sm text-slate-600">
        <li><code>authority</code> = URL base del SSO (ej. https://sso.miempresa.com)</li>
        <li><code>client_id</code> = Client ID registrado en Aplicaciones</li>
        <li><code>redirect_uri</code> = ruta de callback de tu app, registrada en Redirect URIs</li>
        <li><code>scope</code> = <code>openid profile email</code></li>
      </ul>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        1. Instalar librería
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
npm install oidc-client-ts</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        2. Configurar el usuario OIDC
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
import {{ '{' }} UserManager {{ '}' }} from 'oidc-client-ts';

const userManager = new UserManager({{ '{' }}
  authority: 'https://sso.miempresa.com',
  client_id: 'mi-app',
  redirect_uri: window.location.origin + '/callback',
  post_logout_redirect_uri: window.location.origin,
  scope: 'openid profile email',
  response_type: 'code',
{{ '}' }});</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        3. Login, callback y tokens
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
// Iniciar login (redirige al SSO: password + 2FA)
await userManager.signinRedirect();

// En la ruta /callback, al volver del SSO
await userManager.signinRedirectCallback();

// Leer sesión
const user = await userManager.getUser();
const token = user?.access_token;   // Renovar antes de que expire
await userManager.signinSilent();   // refresh silencioso

// Logout
await userManager.signoutRedirect();</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        4. En componentes (react-oidc-context)
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
npm install react-oidc-context

import {{ '{' }} AuthProvider {{ '}' }} from 'react-oidc-context';

root.render(
  &lt;AuthProvider {{ '{' }}...settings{{ '}' }}&gt;
    &lt;App /&gt;
  &lt;/AuthProvider&gt;
);

// En cualquier componente:
const {{ '{' }} isAuthenticated, user {{ '}' }} = useAuth();</pre>

      <div class="mt-6 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Nota de seguridad</p>
        <ul class="mt-2 list-disc space-y-1 pl-5">
          <li>
            En SPA pura usa PKCE y renueva con <code>signinSilent()</code>; evita guardar tokens en
            <code>localStorage</code> si tu app puede usar un backend (BFF) que los guarde en
            cookies httpOnly.
          </li>
          <li>Valida siempre que el <code>state</code> coincida (la librería lo hace por ti).</li>
          <li>Nunca expongas un Client Secret en código del navegador.</li>
        </ul>
      </div>
    </div>
  `,
})
export class DocsReactComponent {}
