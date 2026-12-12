import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-endpoints',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Referencia de endpoints</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Los endpoints OIDC viven en la raíz del servidor SSO (ej.
        <code>https://sso.miempresa.com</code>) y la API REST bajo <code>/api/v1</code>.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Descubrimiento OpenID Connect
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Método</th>
              <th class="px-4 py-2.5 font-semibold">Ruta</th>
              <th class="px-4 py-2.5 font-semibold">Descripción</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">GET</td>
              <td class="px-4 py-2.5"><code>/.well-known/openid-configuration</code></td>
              <td class="px-4 py-2.5">Issuer, endpoints, scopes y claims soportados</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">GET</td>
              <td class="px-4 py-2.5"><code>/.well-known/jwks.json</code></td>
              <td class="px-4 py-2.5">Claves de firma de los tokens</td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        OAuth 2.0 / OIDC
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Método</th>
              <th class="px-4 py-2.5 font-semibold">Ruta</th>
              <th class="px-4 py-2.5 font-semibold">Descripción</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">GET</td>
              <td class="px-4 py-2.5"><code>/oauth/authorize</code></td>
              <td class="px-4 py-2.5">
                Inicia el login en el navegador. Parámetros: <code>client_id</code>,
                <code>redirect_uri</code>, <code>response_type=code</code>, <code>scope</code>,
                <code>state</code>, <code>code_challenge</code>,
                <code>code_challenge_method=S256</code>
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">POST</td>
              <td class="px-4 py-2.5"><code>/oauth/authorize</code></td>
              <td class="px-4 py-2.5">
                Emite el código de autorización cuando el usuario ya inició sesión. Requiere
                <code>Authorization: Bearer</code>. Body: <code>response_type=code</code>,
                <code>client_id</code>, <code>redirect_uri</code>, <code>scope</code>,
                <code>state</code>, <code>code_challenge</code>, <code>code_challenge_method</code>.
                Respuesta: <code>{{ '{' }} code, state, redirect_uri {{ '}' }}</code>
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">POST</td>
              <td class="px-4 py-2.5"><code>/oauth/token</code></td>
              <td class="px-4 py-2.5">
                Cánjea el código por tokens o renueva. Body JSON: <code>grant_type</code> (<code
                  >authorization_code</code
                >
                | <code>refresh_token</code>), <code>code</code>, <code>code_verifier</code>,
                <code>client_id</code>, <code>client_secret</code>, <code>redirect_uri</code> /
                <code>refresh_token</code>
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">GET</td>
              <td class="px-4 py-2.5"><code>/oauth/userinfo</code></td>
              <td class="px-4 py-2.5">
                Datos del usuario. Requiere <code>Authorization: Bearer ACCESS_TOKEN</code>
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">POST</td>
              <td class="px-4 py-2.5"><code>/oauth/introspect</code></td>
              <td class="px-4 py-2.5">
                Valida si un token está activo. Body: <code>token</code>,
                <code>token_type_hint</code>
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">POST</td>
              <td class="px-4 py-2.5"><code>/oauth/revoke</code></td>
              <td class="px-4 py-2.5">
                Revoca un token. Body: <code>token</code>, <code>token_type_hint</code>,
                <code>client_id</code>, <code>client_secret</code>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Respuesta de /oauth/token
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
        >{{ '{' }}
  "access_token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refresh_token": "bG9uZy1yZWZyZXNoLXRva2Vu...",
  "token_type": "Bearer",
  "expires_in": 3600,
  "id_token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
{{ '}' }}</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Claims de /oauth/userinfo
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Claim</th>
              <th class="px-4 py-2.5 font-semibold">Descripción</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5"><code>sub</code></td>
              <td class="px-4 py-2.5">Identificador del usuario</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>email</code></td>
              <td class="px-4 py-2.5">Correo electrónico</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>preferred_username</code></td>
              <td class="px-4 py-2.5">Usuario</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>given_name</code></td>
              <td class="px-4 py-2.5">Nombre</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>family_name</code></td>
              <td class="px-4 py-2.5">Apellido</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>email_verified</code></td>
              <td class="px-4 py-2.5">Email confirmado (true/false)</td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Ejemplo: canjear código por token
      </h2>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
curl -X POST https://sso.miempresa.com/oauth/token \\
  -H "Content-Type: application/json" \\
  -d &#64;payload.json</pre>
      <p class="text-sm text-slate-500">payload.json:</p>
      <pre
        class="my-2 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
        >{{ '{' }}
  "grant_type": "authorization_code",
  "code": "CODIGO_DEL_CALLBACK",
  "code_verifier": "VERIFIER_DEL_LOGIN",
  "client_id": "mi-app",
  "client_secret": "TU-SECRET",
  "redirect_uri": "https://miapp.com/callback"
{{ '}' }}</pre>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        API REST del dashboard (bajo /api/v1)
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Ruta</th>
              <th class="px-4 py-2.5 font-semibold">Descripción</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5"><code>GET /health</code></td>
              <td class="px-4 py-2.5">Sondeo de vida del servicio</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>POST /auth/login</code></td>
              <td class="px-4 py-2.5">Login con usuario/email + contraseña (puede exigir 2FA)</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>POST /auth/login/mfa</code></td>
              <td class="px-4 py-2.5">Valida el código TOTP del segundo factor</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>POST /auth/refresh-token</code></td>
              <td class="px-4 py-2.5">Renueva el par access/refresh token</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>POST /auth/revoke-token</code></td>
              <td class="px-4 py-2.5">Revoca un token de la API</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>GET /setup/status</code></td>
              <td class="px-4 py-2.5">Estado de la instalación (primer superadmin)</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  `,
})
export class DocsEndpointsComponent {}
