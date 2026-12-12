import { Component, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-docs-home',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Documentación de Auth0rize</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Plataforma de identidad y SSO auto-hospedada: usuarios, autenticación multifactor (2FA),
        dominios, aplicaciones cliente y estándares OAuth 2.0 / OpenID Connect. Se instala en tu
        propio servidor, por lo que tú controlas los datos, los secretos y las políticas de acceso.
      </p>

      <div class="mt-6 grid gap-4 sm:grid-cols-2">
        <a
          routerLink="/docs/integracion"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500 hover:shadow-sm"
        >
          <p class="font-semibold text-slate-900">Integración SSO (paso a paso)</p>
          <p class="mt-1 text-sm text-slate-500">
            Qué datos obtener de la plataforma y cómo conectar cualquier aplicación.
          </p>
        </a>
        <a
          routerLink="/docs/funcionalidades"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500 hover:shadow-sm"
        >
          <p class="font-semibold text-slate-900">Dominios, negocios y aplicaciones</p>
          <p class="mt-1 text-sm text-slate-500">
            Para qué sirve cada módulo y cómo se relacionan dentro de la plataforma.
          </p>
        </a>
        <a
          routerLink="/docs/endpoints"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500 hover:shadow-sm"
        >
          <p class="font-semibold text-slate-900">Referencia de endpoints</p>
          <p class="mt-1 text-sm text-slate-500">
            Descubrimiento OIDC, authorize, token, userinfo, introspección y revocación.
          </p>
        </a>
        <a
          routerLink="/docs/seguridad"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500 hover:shadow-sm"
        >
          <p class="font-semibold text-slate-900">Seguridad</p>
          <p class="mt-1 text-sm text-slate-500">
            Checklist de buenas prácticas: HTTPS, PKCE, manejo de secretos y tokens.
          </p>
        </a>
        <a
          routerLink="/docs/hosting"
          class="rounded-lg border border-slate-200 p-4 transition hover:border-teal-500 hover:shadow-sm"
        >
          <p class="font-semibold text-slate-900">Despliegue self-hosted</p>
          <p class="mt-1 text-sm text-slate-500">
            Cómo instalar el stack completo en tu servidor y operarlo.
          </p>
        </a>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Integración por tecnología
      </h2>
      <div class="mt-3 flex flex-wrap gap-2">
        <a
          routerLink="/docs/react"
          class="rounded-full border border-slate-200 px-4 py-1.5 text-sm font-medium text-slate-600 transition hover:border-teal-500 hover:text-teal-700"
          >React</a
        >
        <a
          routerLink="/docs/angular"
          class="rounded-full border border-slate-200 px-4 py-1.5 text-sm font-medium text-slate-600 transition hover:border-teal-500 hover:text-teal-700"
          >Angular</a
        >
        <a
          routerLink="/docs/dotnet"
          class="rounded-full border border-slate-200 px-4 py-1.5 text-sm font-medium text-slate-600 transition hover:border-teal-500 hover:text-teal-700"
          >.NET</a
        >
        <a
          routerLink="/docs/node"
          class="rounded-full border border-slate-200 px-4 py-1.5 text-sm font-medium text-slate-600 transition hover:border-teal-500 hover:text-teal-700"
          >Node.js / Nest.js</a
        >
        <a
          routerLink="/docs/vue"
          class="rounded-full border border-slate-200 px-4 py-1.5 text-sm font-medium text-slate-600 transition hover:border-teal-500 hover:text-teal-700"
          >Vue</a
        >
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Arquitectura
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        Auth0rize funciona como proveedor central de identidad. Tus aplicaciones delegan el login en
        él y reciben tokens firmados para identificar al usuario:
      </p>
      <pre
        class="my-4 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
      >
+---------------------+          +--------------------------------+
| Tu aplicación       |  OAuth2  | Auth0rize (en tu servidor)     |
| React, .NET, etc.   |&lt;--------&gt;| /oauth/authorize               |
+---------------------+          | /oauth/token                   |
           |                      | /oauth/userinfo                |
           |  Bearer token        +---------------+----------------+
           +--------------------------------------|
                                                  v
                                     PostgreSQL (usuarios, 2FA,
                                     tokens, dominios, auditoría)</pre>

      <div class="rounded-lg border border-sky-200 bg-sky-50 p-4 text-sm text-sky-800">
        <p class="font-semibold">Auto-hospedado</p>
        <p class="mt-1">
          La plataforma se instala en tu infraestructura (API + dashboard + PostgreSQL). Nada sale
          de tu red salvo lo que tú expongas: el SSO vive en tu dominio (por ejemplo
          sso.tuempresa.com) detrás de HTTPS.
        </p>
      </div>
    </div>
  `,
})
export class DocsHomeComponent {}
