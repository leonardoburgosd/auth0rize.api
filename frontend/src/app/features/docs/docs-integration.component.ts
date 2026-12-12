import { Component, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-docs-integration',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Integración SSO &mdash; paso a paso</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Cómo conectar una aplicación a Auth0rize usando el flujo estándar OAuth 2.0 + OpenID Connect
        (Authorization Code con PKCE). Funciona con cualquier framework que soporte OIDC.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        1. Datos que debes obtener de esta plataforma
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Dato</th>
              <th class="px-4 py-2.5 font-semibold">Dónde obtenerlo</th>
              <th class="px-4 py-2.5 font-semibold">Para qué sirve</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
                  >URL base (issuer)</code
                >
              </td>
              <td class="px-4 py-2.5">Dónde instalaste el SSO (ej. https://sso.miempresa.com)</td>
              <td class="px-4 py-2.5">Base de todos los endpoints y del descubrimiento OIDC</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
                  >Client ID</code
                >
              </td>
              <td class="px-4 py-2.5">
                Menú <strong>Aplicaciones</strong> &rarr; nueva/editar aplicación
              </td>
              <td class="px-4 py-2.5">Identificador público de tu aplicación</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
                  >Client Secret</code
                >
              </td>
              <td class="px-4 py-2.5">
                Al crear la aplicación (solo se guarda su hash; se ingresa una vez)
              </td>
              <td class="px-4 py-2.5">
                Autentica a la aplicación <em>confidencial</em> en el backend. Nunca va en el
                navegador
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
                  >Redirect URI</code
                >
              </td>
              <td class="px-4 py-2.5">Aplicaciones &rarr; Redirect URIs (lista blanca exacta)</td>
              <td class="px-4 py-2.5">URL a la que el SSO devuelve el código de autorización</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600">Scopes</code>
              </td>
              <td class="px-4 py-2.5">
                Aplicaciones &rarr; Scopes (mínimo: <code>openid profile email</code>)
              </td>
              <td class="px-4 py-2.5">Qué datos del usuario estás pidiendo</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">
                <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
                  >Discovery</code
                >
              </td>
              <td class="px-4 py-2.5">GET /&#46;well-known/openid-configuration</td>
              <td class="px-4 py-2.5">
                Las librerías OIDC leen de aquí todos los endpoints automáticamente
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="mt-4 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Aplicación confidencial vs. pública</p>
        <p class="mt-1">
          Si tu app tiene backend (SPA con BFF, .NET, Node...) &rarr; <strong>confidencial</strong>:
          usa Client Secret solo en el servidor. Si es una SPA pura (React sin backend) &rarr;
          <strong>pública</strong>: NO usa Client Secret, se autentica únicamente con PKCE.
        </p>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        2. Cómo funciona el flujo
      </h2>
      <ol class="mt-4 list-decimal space-y-2 pl-5 text-sm leading-6 text-slate-600">
        <li>
          Tu aplicación redirige el navegador a
          <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
            >GET /oauth/authorize</code
          >
          con <code>client_id</code>, <code>redirect_uri</code>, <code>response_type=code</code>,
          <code>scope</code>, <code>state</code> y <code>code_challenge</code> (PKCE S256).
        </li>
        <li>
          Auth0rize valida que <code>client_id</code> y <code>redirect_uri</code> estén registrados
          y muestra la pantalla de login (contraseña + código 2FA si el usuario lo tiene activo).
        </li>
        <li>
          Redirige de vuelta a tu <code>redirect_uri</code> con
          <code>?code=...&amp;state=...</code>. Debes verificar que <code>state</code> coincida con
          el que generaste (protección CSRF).
        </li>
        <li>
          Tu backend canjea el código en
          <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
            >POST /oauth/token</code
          >
          junto con el <code>code_verifier</code> (y el <code>client_secret</code> si es
          confidencial).
        </li>
        <li>
          Recibes <code>accessToken</code> (caduca), <code>refreshToken</code> (renovable) e
          <code>idToken</code>.
        </li>
        <li>
          Con el access token consultas
          <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
            >GET /oauth/userinfo</code
          >
          y accedes a tus APIs protegidas con <code>Authorization: Bearer ...</code>.
        </li>
      </ol>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        3. Pasos de integración
      </h2>
      <ol class="mt-4 list-decimal space-y-2 pl-5 text-sm leading-6 text-slate-600">
        <li>
          <strong>Instala la plataforma</strong> en tu servidor y crea el primer superadmin (ver
          <a routerLink="/docs/hosting" class="font-medium text-teal-700 underline"
            >Despliegue self-hosted</a
          >).
        </li>
        <li>
          <strong>Registra tu aplicación</strong> en el menú Aplicaciones: nombre, Client ID, Client
          Secret (si es confidencial), Redirect URIs exactas (HTTPS, sin comodines) y scopes.
        </li>
        <li>
          <strong>Copia los datos</strong> de la tabla&nbsp;1 (URL base, Client ID, secret, URIs,
          scopes).
        </li>
        <li>
          <strong>Configura tu app</strong> con: issuer/authority = URL base, client_id,
          redirect_uri, scope <code>openid profile email</code>, response_type <code>code</code> y
          PKCE <code>S256</code>. Toda librería OIDC de tu framework lo soporta.
        </li>
        <li>
          <strong>Implementa el callback</strong>: procesa el <code>?code&amp;state</code> recibido
          y canjea el token contra <code>/oauth/token</code>.
        </li>
        <li>
          <strong>Guarda y renueva los tokens</strong> (consulta
          <a routerLink="/docs/seguridad" class="font-medium text-teal-700 underline">Seguridad</a>
          para dónde almacenarlos) y habilita refresh antes de que expiren.
        </li>
        <li>
          <strong>Prueba el ciclo completo</strong>: login &rarr; 2FA &rarr; callback &rarr;
          userinfo &rarr; refresh &rarr; logout.
        </li>
      </ol>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        4. Cierre de sesión
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        En tu app: revoca el refresh token (<code
          class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
          >POST /oauth/revoke</code
        >), limpia los tokens almacenados y redirige al usuario a tu propia pantalla de logout. La
        sesión de Auth0rize se elimina con <code>logout</code> del navegador.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        5. Elige tu tecnología
      </h2>
      <div class="mt-4 grid gap-3 sm:grid-cols-2">
        <a
          routerLink="/docs/react"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500"
          ><p class="font-semibold text-slate-900">React</p>
          <p class="text-sm text-slate-500">oidc-client-ts / react-oidc-context</p></a
        >
        <a
          routerLink="/docs/angular"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500"
          ><p class="font-semibold text-slate-900">Angular</p>
          <p class="text-sm text-slate-500">angular-oauth2-oidc</p></a
        >
        <a
          routerLink="/docs/dotnet"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500"
          ><p class="font-semibold text-slate-900">.NET</p>
          <p class="text-sm text-slate-500">OpenIdConnect + JwtBearer</p></a
        >
        <a
          routerLink="/docs/node"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500"
          ><p class="font-semibold text-slate-900">Node.js / Next.js</p>
          <p class="text-sm text-slate-500">openid-client / NextAuth</p></a
        >
      </div>

      <div class="mt-6 rounded-lg border border-teal-200 bg-teal-50 p-4 text-sm text-teal-800">
        <p class="font-semibold">Endpoints y respuestas de ejemplo</p>
        <p class="mt-1">
          La referencia completa de <code>/oauth/*</code>, discovery, claims y ejemplos
          <code>curl</code> está en
          <a routerLink="/docs/endpoints" class="font-medium underline">Referencia de endpoints</a>.
        </p>
      </div>
    </div>
  `,
})
export class DocsIntegrationComponent {}
