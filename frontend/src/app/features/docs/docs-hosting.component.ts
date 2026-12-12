import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-docs-hosting',
  standalone: true,
  imports: [],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="max-w-4xl">
      <h1 class="text-2xl font-bold text-slate-900">Despliegue self-hosted</h1>
      <p class="mt-2 text-sm leading-6 text-slate-500">
        Auth0rize se instala en tu propio servidor: tú controlas la base de datos, los secretos, los
        certificados TLS y los respaldos.
      </p>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Componentes
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Componente</th>
              <th class="px-4 py-2.5 font-semibold">Tecnología</th>
              <th class="px-4 py-2.5 font-semibold">Puerto (interno)</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5">Base de datos</td>
              <td class="px-4 py-2.5">PostgreSQL 16 (Docker)</td>
              <td class="px-4 py-2.5">5433</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">API SSO</td>
              <td class="px-4 py-2.5">ASP.NET Core 8</td>
              <td class="px-4 py-2.5">5000</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Dashboard</td>
              <td class="px-4 py-2.5">Angular (estáticos)</td>
              <td class="px-4 py-2.5">4200 (o servidos por nginx)</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5">Reverse proxy</td>
              <td class="px-4 py-2.5">Nginx / Caddy + TLS</td>
              <td class="px-4 py-2.5">80 / 443 (público)</td>
            </tr>
          </tbody>
        </table>
      </div>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Pasos
      </h2>
      <ol class="mt-4 list-decimal space-y-3 pl-5 text-sm leading-6 text-slate-600">
        <li>
          <strong>Servidor y dominio.</strong> Ubuntu/Windows con Docker; apunta un dominio (ej.
          sso.tuempresa.com) al servidor y emite certificado TLS (Let's Encrypt / Caddy automático).
        </li>
        <li>
          <strong>Base de datos.</strong>
          <pre
            class="my-2 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
          >
docker run -d --name auth0rize-db -p 5433:5432 \\
  -e POSTGRES_DB=auth0rize -e POSTGRES_USER=auth0rize \\
  -e POSTGRES_PASSWORD=CLAVE_FUERTE -v pgdata:/var/lib/postgresql/data \\
  postgres:16</pre>
          Luego crea el esquema con el archivo <code>db.sql</code> incluido en el repositorio del
          API.
        </li>
        <li>
          <strong>API.</strong> Publica el proyecto <code>auth0rize.api</code> y ajusta
          <code>appsettings.json</code> (tabla siguiente). Ejecuta como servicio (systemd/Windows
          Service).
        </li>
        <li>
          <strong>Dashboard.</strong> Compila con <code>ng build</code> y sirve la carpeta
          <code>dist</code> desde el reverse proxy. Apunta <code>environment.apiUrl</code> al
          dominio del SSO.
        </li>
        <li>
          <strong>Reverse proxy.</strong> Ejemplo Nginx:
          <pre
            class="my-2 overflow-x-auto rounded-lg bg-slate-900 p-4 font-mono text-xs leading-5 text-slate-100"
          >
location /            {{ '{' }} root /var/www/dashboard; try_files $uri $uri/ /index.html; {{ '}' }}
location /api         {{ '{' }} proxy_pass http://127.0.0.1:5000; {{ '}' }}
location /oauth       {{ '{' }} proxy_pass http://127.0.0.1:5000; {{ '}' }}
location /.well-known {{ '{' }} proxy_pass http://127.0.0.1:5000; {{ '}' }}

proxy_set_header Host $host;
proxy_set_header X-Forwarded-Proto $scheme;</pre>
          El issuer se calcula con el esquema/host recibidos: sin <code>X-Forwarded-Proto</code> el
          discovery quedaría en HTTP y las librerías OIDC rechazarán el issuer.
        </li>
        <li>
          <strong>Primer arranque.</strong> Abre el dashboard: <code>/setup</code> detecta que no
          hay superadmin y guía la creación de la cuenta maestra con 2FA obligatorio (QR) y correo
          de verificación (requiere SMTP configurado).
        </li>
        <li>
          <strong>Operación.</strong> Backups con <code>pg_dump</code>, logs en <code>logs/</code>,
          firewall (solo 80/443) y actualizaciones periódicas.
        </li>
      </ol>

      <h2 class="mt-8 border-b border-slate-200 pb-2 text-lg font-semibold text-slate-900">
        Configuración clave (appsettings.json)
      </h2>
      <div class="mt-4 overflow-x-auto rounded-lg border border-slate-200">
        <table class="w-full text-sm">
          <thead class="bg-slate-50">
            <tr class="text-left text-xs uppercase tracking-wide text-slate-500">
              <th class="px-4 py-2.5 font-semibold">Sección</th>
              <th class="px-4 py-2.5 font-semibold">Para qué</th>
            </tr>
          </thead>
          <tbody class="divide-y divide-slate-100 text-slate-600">
            <tr>
              <td class="px-4 py-2.5"><code>ConnectionStrings:Default</code></td>
              <td class="px-4 py-2.5">PostgreSQL del SSO</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>Jwt:Issuer / Audience / SigningKey</code></td>
              <td class="px-4 py-2.5">Emisión/firma de tokens (rotar en producción)</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>Encryption:Key</code></td>
              <td class="px-4 py-2.5">Cifra secretos 2FA de los usuarios (backup crítico)</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>Frontend:BaseUrl</code></td>
              <td class="px-4 py-2.5">URL pública del dashboard (enlaces de correo/setup)</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>Email:*</code></td>
              <td class="px-4 py-2.5">
                SMTP para verificación de correo, reset de contraseña y avisos
              </td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>Cors:AllowedOrigins</code></td>
              <td class="px-4 py-2.5">Orígenes permitidos para llamadas a la API</td>
            </tr>
            <tr>
              <td class="px-4 py-2.5"><code>RateLimiting:*</code></td>
              <td class="px-4 py-2.5">Límite de peticiones (100/min por defecto)</td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="mt-6 rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
        <p class="font-semibold">Antes de producción</p>
        <ul class="mt-2 list-disc space-y-1 pl-5">
          <li>
            Cambia <code>Jwt:SigningKey</code> y <code>Encryption:Key</code> por valores propios de
            32+ caracteres.
          </li>
          <li>
            Completa credenciales SMTP reales (si no, los correos de verificación no se envían).
          </li>
          <li>
            Verifica que el discovery responda en HTTPS:
            <code>https://sso.tuempresa.com/.well-known/openid-configuration</code>.
          </li>
        </ul>
      </div>
    </div>
  `,
})
export class DocsHostingComponent {}
