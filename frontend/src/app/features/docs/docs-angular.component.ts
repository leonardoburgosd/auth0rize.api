import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-angular',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO en Angular</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Con la librería oficial <code>angular-oauth2-oidc</code>: descubre automáticamente los
        endpoints desde <code>/.well-known/openid-configuration</code> y maneja PKCE, state y
        tokens.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Datos necesarios
      </h2>
      <ul class="mt-3 list-disc space-y-1 pl-5 text-sm text-slate-600">
        <li><code>issuer</code> = URL base del SSO (debe coincidir con el issuer del discovery)</li>
        <li><code>clientId</code> = Client ID registrado en Aplicaciones</li>
        <li><code>redirectUri</code> = ruta de callback, registrada en Redirect URIs</li>
        <li>Scopes: <code>openid profile email</code></li>
      </ul>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        1. Instalar
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
npm install angular-oauth2-oidc</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        2. Configuración (app.config.ts)
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
import {{ '{' }} AuthConfig, provideOAuthService {{ '}' }} from 'angular-oauth2-oidc';

export const authConfig: AuthConfig = {{ '{' }}
  issuer: 'https://sso.miempresa.com',
  clientId: 'mi-app',
  redirectUri: window.location.origin,
  responseType: 'code',
  scope: 'openid profile email',
  usePKCE: true,
{{ '}' }};

// providers: [provideOAuthService(authConfig)]</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        3. Iniciar sesión y procesar el callback
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
async initAuth(): Promise&lt;void&gt; {{ '{' }}
  await this.oauthService.loadDiscoveryDocument();   // lee el discovery del SSO
  await this.oauthService.tryLogin();                // procesa ?code=... del callback

  if (!this.oauthService.hasValidIdToken()) {{ '{' }}
    this.oauthService.initCodeFlow();                // redirige al login del SSO
  {{ '}' }}

  this.oauthService.setupAutomaticSilentRefresh();   // renueva el token solo
{{ '}' }}

// Obtener datos del usuario y token
const claims = this.oauthService.getIdentity();
const token = this.oauthService.getAccessToken();</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        4. Proteger rutas
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
// En tus guards verifica la sesión válida y, si no existe, inicia el flujo:
if (!this.oauthService.hasValidAccessToken()) {{ '{' }}
  this.oauthService.initCodeFlow();
  return false;
{{ '}' }}
return true;</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        5. Logout
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
await this.oauthService.revokeAndLogout();  // revoca el token y cierra sesión</pre>

      <div class="mt-6 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Nota de seguridad</p>
        <ul class="mt-2 list-disc space-y-1 pl-5">
          <li><code>usePKCE: true</code> siempre; en apps sin backend no se usa Client Secret.</li>
          <li>
            Preferiblemente guarda los tokens en memoria/sessionStorage y evita
            <code>localStorage</code>.
          </li>
          <li>
            Configura <code>Cors:AllowedOrigins</code> en la API con el dominio exacto de tu app.
          </li>
        </ul>
      </div>
    </div>
  `,
})
export class DocsAngularComponent {}
