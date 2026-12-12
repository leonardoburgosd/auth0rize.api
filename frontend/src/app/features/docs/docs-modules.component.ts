import { Component, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-docs-modules',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Dominios, negocios y aplicaciones</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Auth0rize organiza la identidad en tres módulos complementarios: el
        <strong>dominio</strong> define el contexto de autenticación, el
        <strong>negocio</strong> segmenta la organización dentro de ese contexto y la
        <strong>aplicación</strong> representa al cliente que delega el login en la plataforma.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Resumen
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Módulo</th>
              <th class="px-4 py-2.5 font-semibold">Propósito</th>
              <th class="px-4 py-2.5 font-semibold">Dónde se administra</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5 font-semibold text-slate-900">Dominios</td>
              <td class="px-4 py-2.5">
                Contexto de autenticación (tenant): agrupa usuarios, negocios y páginas SSO, y
                determina el dominio de correo asociado.
              </td>
              <td class="px-4 py-2.5">Dashboard &rarr; Dominios</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5 font-semibold text-slate-900">Negocios</td>
              <td class="px-4 py-2.5">
                Segmenta la organización dentro de un dominio: empresas, sucursales o unidades de
                negocio para agrupar usuarios y permisos.
              </td>
              <td class="px-4 py-2.5">Dashboard &rarr; Negocios</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5 font-semibold text-slate-900">Aplicaciones</td>
              <td class="px-4 py-2.5">
                Clientes OAuth 2.0 / OpenID Connect que delegan el inicio de sesión en Auth0rize y
                reciben tokens del usuario.
              </td>
              <td class="px-4 py-2.5">Dashboard &rarr; Aplicaciones</td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-10 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Dominios
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        <strong>Propósito:</strong> representar un contexto de autenticación independiente, por
        ejemplo una marca, un tenant o una organización. Cada dominio tiene su propio conjunto de
        páginas SSO y plantillas de login, por lo que permite ofrecer experiencias distintas sin
        mezclar usuarios ni diseños.
      </p>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          Agrupa a los usuarios que inician sesión en ese contexto (la asignación se hace desde el
          detalle del usuario).
        </li>
        <li>
          Contiene las <strong>páginas SSO</strong> del dominio: inicio de sesión, recuperación,
          restablecimiento, MFA y confirmación de cuenta.
        </li>
        <li>
          Define el <strong>dominio de correo</strong> que identifica a la organización al asociar
          cuentas.
        </li>
        <li>
          Guarda un <strong>logo</strong> (PNG, JPG, WEBP, GIF o SVG) que se muestra en todas las
          plantillas SSO del dominio.
        </li>
        <li>
          Sus plantillas se abren desde Dominios con el botón <strong>Páginas SSO</strong> (ruta
          <code class="rounded bg-slate-100 px-1.5 py-0.5 text-xs text-rose-600"
            >/sso?domainId=&lt;id&gt;</code
          >).
        </li>
      </ul>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Campo</th>
              <th class="px-4 py-2.5 font-semibold">Uso</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">Código</td>
              <td class="px-4 py-2.5">Identificador corto y único del contexto.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Nombre y descripción</td>
              <td class="px-4 py-2.5">Etiqueta legible para el equipo administrador.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Dominio de correo</td>
              <td class="px-4 py-2.5">
                Sufijo corporativo (por ejemplo <code>miempresa.com</code>) asociado al dominio.
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Logo</td>
              <td class="px-4 py-2.5">
                Imagen que se muestra en todas las plantillas SSO del dominio; si falta, se usa el
                icono por defecto.
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Estado</td>
              <td class="px-4 py-2.5">
                Activo/Inactivo para suspender el contexto sin eliminarlo.
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-10 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Negocios
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        <strong>Propósito:</strong> segmentar la organización dentro de un dominio. Un negocio
        representa una empresa, sucursal, franquicia o unidad operativa, y sirve para agrupar
        usuarios y aplicar permisos o reportes por ese segmento.
      </p>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          Cada negocio pertenece a un <strong>dominio</strong> y hereda su contexto de
          autenticación.
        </li>
        <li>Un usuario puede estar asignado a uno o varios negocios.</li>
        <li>
          Permite separar la operación de una misma organización sin crear un dominio adicional.
        </li>
        <li>
          Usa el estado <strong>Activo/Inactivo</strong> para suspender un negocio sin borrar su
          historial.
        </li>
      </ul>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Campo</th>
              <th class="px-4 py-2.5 font-semibold">Uso</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">Código</td>
              <td class="px-4 py-2.5">Identificador corto del negocio.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Nombre y descripción</td>
              <td class="px-4 py-2.5">Datos legibles para identificar la empresa o unidad.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Dominio</td>
              <td class="px-4 py-2.5">Dominio al que pertenece el negocio.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Estado</td>
              <td class="px-4 py-2.5">Activo/Inactivo.</td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-10 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Aplicaciones
      </h2>
      <p class="mt-3 text-sm leading-6 text-slate-600">
        <strong>Propósito:</strong> registrar los clientes OAuth 2.0 / OpenID Connect que van a
        delegar el login en Auth0rize. Cada aplicación obtiene un <strong>Client ID</strong>, un
        conjunto de <strong>Redirect URIs</strong> permitidas y los <strong>scopes</strong> que
        puede solicitar; con eso la plataforma emite tokens firmados para identificar al usuario.
      </p>
      <ul class="mt-3 list-disc space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>
          <strong>Pública</strong> (SPA o móvil): no tiene secreto; usa Authorization Code con PKCE.
        </li>
        <li>
          <strong>Confidencial</strong> (backend/API): recibe un Client Secret que solo debe vivir
          en el servidor.
        </li>
        <li>
          Las Redirect URIs se validan de forma exacta: solo se devuelve el código a las URLs
          registradas.
        </li>
        <li>
          El Client Secret se muestra únicamente al crear la aplicación; después solo se guarda su
          hash.
        </li>
      </ul>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Campo</th>
              <th class="px-4 py-2.5 font-semibold">Uso</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">Client ID</td>
              <td class="px-4 py-2.5">Identificador público de la aplicación.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Confidencial</td>
              <td class="px-4 py-2.5">
                Indica si la aplicación puede custodiar un secreto en el servidor.
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Redirect URIs</td>
              <td class="px-4 py-2.5">Lista blanca de callbacks autorizados.</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Scopes</td>
              <td class="px-4 py-2.5">
                Datos del usuario que la aplicación puede solicitar (mínimo
                <code>openid profile email</code>).
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Estado</td>
              <td class="px-4 py-2.5">Activo/Inactivo para bloquear nuevos inicios de sesión.</td>
            </tr>
          </tbody>
        </table>
      </div>
      <p class="mt-4 text-sm leading-6 text-slate-600">
        Para conectar una aplicación paso a paso consulta
        <a routerLink="/docs/integracion" class="font-medium text-teal-600 hover:underline"
          >Integración SSO</a
        >
        y la lista de operaciones disponibles en
        <a routerLink="/docs/endpoints" class="font-medium text-teal-600 hover:underline"
          >Referencia de endpoints</a
        >.
      </p>

      <h2 class="mt-10 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Orden recomendado
      </h2>
      <ol class="mt-3 list-decimal space-y-1.5 pl-5 text-sm leading-6 text-slate-600">
        <li>Crear el <strong>dominio</strong> con su dominio de correo.</li>
        <li>Crear los <strong>negocios</strong> que pertenecen a ese dominio.</li>
        <li>
          Crear o asignar los <strong>usuarios</strong> desde Usuarios &rarr; detalle, incluyendo
          dominio y negocio.
        </li>
        <li>
          Registrar la <strong>aplicación</strong> con su Client ID y tipo (pública o confidencial).
        </li>
        <li>Configurar <strong>Redirect URIs</strong> y <strong>scopes</strong> exactos.</li>
        <li>Probar el login con Authorization Code + PKCE.</li>
        <li>
          Personalizar las <strong>plantillas SSO</strong> del dominio si necesitas una experiencia
          propia; el logo configurado en el dominio se aplica a todas las plantillas.
        </li>
      </ol>

      <div class="mt-6 rounded-lg border border-sky-200 bg-sky-50 p-4 text-sm text-sky-800">
        <p class="font-semibold">Regla práctica</p>
        <p class="mt-1">
          Un dominio por contexto de login; varios negocios dentro del dominio para segmentar la
          operación; una aplicación por cliente OAuth. Si solo quieres suspender algo, desactívalo
          antes de eliminarlo.
        </p>
      </div>
    </div>
  `,
})
export class DocsModulesComponent {}
