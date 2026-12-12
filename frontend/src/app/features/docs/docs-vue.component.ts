import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-vue',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO en Vue</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        SPA con PKCE sin Client Secret, usando <code>oidc-client-ts</code> (misma librería que
        React) o <code>vue-oidc-client</code>.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        1. Instalar
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
npm install oidc-client-ts</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        2. Servicio de autenticación
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
import {{ '{' }} UserManager {{ '}' }} from 'oidc-client-ts';

export const userManager = new UserManager({{ '{' }}
  authority: 'https://sso.miempresa.com',
  client_id: 'mi-app',
  redirect_uri: window.location.origin + '/callback',
  post_logout_redirect_uri: window.location.origin,
  scope: 'openid profile email',
  response_type: 'code',
{{ '}' }});</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        3. Guard del router
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
router.beforeEach(async (to) =&gt;
  {{ '{' }}
    // Ruta /callback: procesa la vuelta del SSO
    if (to.path === '/callback') {{ '{' }}
      await userManager.signinRedirectCallback();
      return '/';
    {{ '}' }}

    const user = await userManager.getUser();
    if (to.meta.requiresAuth &amp;&amp; !user) {{ '{' }}
      return userManager.signinRedirect();     // login en el SSO
    {{ '}' }}
    return true;
  {{ '}' }}
);</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        4. Usar el token y cerrar sesión
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
const user = await userManager.getUser();
const token = user?.access_token;    // Authorization: Bearer ...

await userManager.signinSilent();    // refresh
await userManager.signoutRedirect(); // logout</pre>

      <div class="mt-6 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Nota de seguridad</p>
        <ul class="mt-2 list-disc space-y-1 pl-5">
          <li>PKCE S256 y <code>state</code> los maneja la librería: no los implementes a mano.</li>
          <li>Guarda los tokens en memoria o sessionStorage; evita localStorage en producción.</li>
          <li>Si tu app tiene backend, deja los tokens ahí (BFF) y expón solo cookies httpOnly.</li>
        </ul>
      </div>
    </div>
  `,
})
export class DocsVueComponent {}
